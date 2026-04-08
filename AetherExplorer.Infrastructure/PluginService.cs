using AetherExplorer.Core.Interfaces;
using AetherExplorer.Core.Models;
using McMaster.NETCore.Plugins;
using Microsoft.Extensions.Logging;

namespace AetherExplorer.Infrastructure;

/// <summary>
/// Dynamically loads plugin DLLs from the plugins directory using McMaster.NETCore.Plugins.
/// Each plugin runs in its own AssemblyLoadContext for isolation.
/// </summary>
public sealed class PluginService : IPluginService
{
    private readonly ILogger<PluginService> _log;
    private readonly IServiceProvider _services;
    private readonly List<IFileExplorerPlugin> _plugins = [];
    private readonly List<PluginLoader> _loaders = [];

    public PluginService(ILogger<PluginService> log, IServiceProvider services)
    {
        _log = log;
        _services = services;
    }

    public IReadOnlyList<IFileExplorerPlugin> Plugins => _plugins.AsReadOnly();

    public async Task LoadPluginsAsync(string pluginsDirectory, CancellationToken ct = default)
    {
        if (!Directory.Exists(pluginsDirectory))
        {
            _log.LogInformation("Plugins directory not found, skipping: {Dir}", pluginsDirectory);
            return;
        }

        var pluginDirs = Directory.GetDirectories(pluginsDirectory);
        foreach (var dir in pluginDirs)
        {
            ct.ThrowIfCancellationRequested();
            var pluginName = Path.GetFileName(dir);
            var dllPath    = Path.Combine(dir, $"{pluginName}.dll");

            if (!File.Exists(dllPath))
            {
                _log.LogWarning("Plugin DLL not found: {Path}", dllPath);
                continue;
            }

            try
            {
                var loader = PluginLoader.CreateFromAssemblyFile(
                    dllPath,
                    sharedTypes: [typeof(IFileExplorerPlugin)],
                    configure: cfg => cfg.EnableHotReload = false);

                _loaders.Add(loader);

                var assembly = loader.LoadDefaultAssembly();
                foreach (var type in assembly.GetTypes()
                    .Where(t => typeof(IFileExplorerPlugin).IsAssignableFrom(t) && !t.IsAbstract))
                {
                    var plugin = (IFileExplorerPlugin)Activator.CreateInstance(type)!;
                    plugin.Initialize(_services);
                    _plugins.Add(plugin);
                    _log.LogInformation("Loaded plugin: {Name} v{Version}", plugin.Name, plugin.Version);
                }
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Failed to load plugin from {Dir}", dir);
            }
        }

        await Task.CompletedTask;
    }

    public IEnumerable<PluginContextAction> GetAllContextActions(IReadOnlyList<FileItem> selection)
    {
        foreach (var plugin in _plugins)
        {
            foreach (var action in plugin.GetContextActions(selection))
                yield return action;
        }
    }

    public IFileExplorerPlugin? FindPreviewProvider(FileItem item)
        => _plugins.FirstOrDefault(p => p.CanPreview(item));

    public void UnloadAll()
    {
        foreach (var p in _plugins) { try { p.Unload(); } catch { /* ignore */ } }
        _plugins.Clear();
        foreach (var l in _loaders) l.Dispose();
        _loaders.Clear();
    }
}

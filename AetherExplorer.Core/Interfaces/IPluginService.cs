using AetherExplorer.Core.Models;

namespace AetherExplorer.Core.Interfaces;

/// <summary>
/// Every plugin must implement this interface.
/// Plugins are loaded from AetherExplorer.Plugins/ at startup via McMaster.NETCore.Plugins.
/// </summary>
public interface IFileExplorerPlugin
{
    string Id          { get; }
    string Name        { get; }
    string Version     { get; }
    string Author      { get; }
    string Description { get; }

    void Initialize(IServiceProvider services);
    void Unload();

    // ── Extension Points ───────────────────────────────────────────────────────
    /// <summary>Context menu actions injected for given items.</summary>
    IEnumerable<PluginContextAction> GetContextActions(IReadOnlyList<FileItem> selection);

    /// <summary>Returns true if this plugin can preview the given item.</summary>
    bool CanPreview(FileItem item);

    /// <summary>Creates a preview control (Avalonia Control) for the given item.</summary>
    object? CreatePreviewControl(FileItem item);
}

public record PluginContextAction(
    string Label,
    string IconKey,
    Func<IReadOnlyList<FileItem>, Task> ExecuteAsync,
    Func<IReadOnlyList<FileItem>, bool>? IsEnabled = null);

/// <summary>Service that loads, manages, and queries all plugins.</summary>
public interface IPluginService
{
    IReadOnlyList<IFileExplorerPlugin> Plugins { get; }
    Task LoadPluginsAsync(string pluginsDirectory, CancellationToken ct = default);
    IEnumerable<PluginContextAction> GetAllContextActions(IReadOnlyList<FileItem> selection);
    IFileExplorerPlugin? FindPreviewProvider(FileItem item);
}

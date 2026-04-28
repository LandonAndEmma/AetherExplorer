using AetherExplorer.Core.Models;
namespace AetherExplorer.Core.Interfaces;
public interface IFileExplorerPlugin
{
    string Id { get; }
    string Name { get; }
    string Version { get; }
    string Author { get; }
    string Description { get; }
    void Initialize(IServiceProvider services);
    void Unload();
    IEnumerable<PluginContextAction> GetContextActions(IReadOnlyList<FileItem> selection);
    bool CanPreview(FileItem item);
    object? CreatePreviewControl(FileItem item);
}
public record PluginContextAction(string Label, string IconKey, Func<IReadOnlyList<FileItem>, Task> ExecuteAsync,
    Func<IReadOnlyList<FileItem>, bool>? IsEnabled = null);
public interface IPluginService
{
    IReadOnlyList<IFileExplorerPlugin> Plugins { get; }
    Task LoadPluginsAsync(string pluginsDirectory, CancellationToken ct = default);
    IEnumerable<PluginContextAction> GetAllContextActions(IReadOnlyList<FileItem> selection);
    IFileExplorerPlugin? FindPreviewProvider(FileItem item);
}

using AetherExplorer.Core.Interfaces;
using AetherExplorer.Core.Models;

namespace AetherExplorer.Plugins;

public sealed class SampleContextPlugin : IFileExplorerPlugin
{
    public string Id => "sample-context-plugin";
    public string Name => "Sample Context Plugin";
    public string Version => "1.0.0";
    public string Author => "AetherExplorer";
    public string Description => "Adds a simple context action.";

    public void Initialize(IServiceProvider services) { }
    public void Unload() { }

    public IEnumerable<PluginContextAction> GetContextActions(IReadOnlyList<FileItem> selection)
    {
        yield return new PluginContextAction(
            "Print Paths",
            "terminal",
            _ => Task.CompletedTask,
            s => s.Count > 0);
    }

    public bool CanPreview(FileItem item) => false;

    public object? CreatePreviewControl(FileItem item) => null;
}

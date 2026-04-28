using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Input.Platform;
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
            "Copy Path to Clipboard",
            "copy",
            async items =>
            {
                if (items.Count == 0) return;
                var paths = string.Join(Environment.NewLine, items.Select(f => f.FullPath));
                var clipboard = GetClipboard();
                if (clipboard != null)
                {
                    await clipboard.SetTextAsync(paths);
                }
            },
            s => s.Count > 0);
    }
    private IClipboard? GetClipboard()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            return desktop.MainWindow?.Clipboard;
        }
        return null;
    }
    public bool CanPreview(FileItem item) => false;
    public object? CreatePreviewControl(FileItem item) => null;
}

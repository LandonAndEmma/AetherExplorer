using AetherExplorer.Core.Models;

namespace AetherExplorer.Core.Interfaces;

/// <summary>
/// Every plugin must implement this interface.
/// Plugins are loaded from AetherExplorer.Plugins/ at startup via McMaster.NETCore.Plugins.
/// </summary>
public interface IFileExplorerPlugin
{
    /// <summary>Unique identifier for the plugin.</summary>
    string Id { get; }
    
    /// <summary>Display name of the plugin.</summary>
    string Name { get; }
    
    /// <summary>Version of the plugin.</summary>
    string Version { get; }
    
    /// <summary>Author of the plugin.</summary>
    string Author { get; }
    
    /// <summary>Description of what the plugin does.</summary>
    string Description { get; }

    /// <summary>
    /// Initializes the plugin with the provided services.
    /// </summary>
    /// <param name="services">The service provider for dependency injection.</param>
    void Initialize(IServiceProvider services);
    
    /// <summary>
    /// Called when the plugin is being unloaded.
    /// </summary>
    void Unload();

    // ── Extension Points ───────────────────────────────────────────────────────
    /// <summary>
    /// Gets context menu actions that should be available for the selected items.
    /// </summary>
    /// <param name="selection">The selected file items.</param>
    /// <returns>Available context actions for the selection.</returns>
    IEnumerable<PluginContextAction> GetContextActions(IReadOnlyList<FileItem> selection);

    /// <summary>
    /// Determines if this plugin can provide a preview for the given item.
    /// </summary>
    /// <param name="item">The file item to preview.</param>
    /// <returns>True if the plugin can preview the item, false otherwise.</returns>
    bool CanPreview(FileItem item);

    /// <summary>
    /// Creates a preview control for the given file item.
    /// </summary>
    /// <param name="item">The file item to create a preview for.</param>
    /// <returns>An Avalonia Control for previewing the item, or null if not available.</returns>
    object? CreatePreviewControl(FileItem item);
}

/// <summary>
/// Represents a context menu action provided by a plugin.
/// </summary>
/// <param name="Label">The display text for the action.</param>
/// <param name="IconKey">Key for the icon to display.</param>
/// <param name="ExecuteAsync">Function to execute when the action is selected.</param>
/// <param name="IsEnabled">Optional function to determine if the action is enabled for a selection.</param>
public record PluginContextAction(
    string Label,
    string IconKey,
    Func<IReadOnlyList<FileItem>, Task> ExecuteAsync,
    Func<IReadOnlyList<FileItem>, bool>? IsEnabled = null);

/// <summary>
/// Service that loads, manages, and queries all plugins.
/// </summary>
public interface IPluginService
{
    /// <summary>
    /// Gets all loaded plugins.
    /// </summary>
    IReadOnlyList<IFileExplorerPlugin> Plugins { get; }
    
    /// <summary>
    /// Loads plugins from the specified directory.
    /// </summary>
    /// <param name="pluginsDirectory">The directory containing plugin assemblies.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task representing the load operation.</returns>
    Task LoadPluginsAsync(string pluginsDirectory, CancellationToken ct = default);
    
    /// <summary>
    /// Gets all context actions available for the selected items.
    /// </summary>
    /// <param name="selection">The selected file items.</param>
    /// <returns>All available context actions from all plugins.</returns>
    IEnumerable<PluginContextAction> GetAllContextActions(IReadOnlyList<FileItem> selection);
    
    /// <summary>
    /// Finds a plugin that can provide a preview for the given item.
    /// </summary>
    /// <param name="item">The file item to find a preview provider for.</param>
    /// <returns>A plugin that can preview the item, or null if none found.</returns>
    IFileExplorerPlugin? FindPreviewProvider(FileItem item);
}

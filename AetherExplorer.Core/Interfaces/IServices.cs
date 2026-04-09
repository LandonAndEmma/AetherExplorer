using AetherExplorer.Core.Models;

namespace AetherExplorer.Core.Interfaces;

// ── Theme Service ─────────────────────────────────────────────────────────────
/// <summary>
/// Service for managing application themes.
/// </summary>
public interface IThemeService
{
    /// <summary>
    /// Gets the name of the currently loaded theme.
    /// </summary>
    string CurrentTheme { get; }
    
    /// <summary>
    /// Gets a list of available built-in themes.
    /// </summary>
    IReadOnlyList<string> AvailableThemes { get; }
    
    /// <summary>
    /// Loads a built-in theme by name.
    /// </summary>
    /// <param name="themeName">The name of the theme to load.</param>
    Task LoadThemeAsync(string themeName);
    
    /// <summary>
    /// Loads a custom theme from an XAML file.
    /// </summary>
    /// <param name="axamlFilePath">Path to the custom theme XAML file.</param>
    Task LoadCustomThemeAsync(string axamlFilePath);
    
    /// <summary>
    /// Event raised when the theme changes.
    /// </summary>
    event EventHandler<string> ThemeChanged;
}

// ── Search Service ────────────────────────────────────────────────────────────
/// <summary>
/// Represents a search query with various filter criteria.
/// </summary>
/// <param name="Root">The root directory to search in.</param>
/// <param name="Pattern">The search pattern (filename or content).</param>
/// <param name="IncludeHidden">Whether to include hidden files.</param>
/// <param name="MinSizeBytes">Minimum file size filter.</param>
/// <param name="MaxSizeBytes">Maximum file size filter.</param>
/// <param name="ModifiedAfter">Modified date filter (after this date).</param>
/// <param name="ModifiedBefore">Modified date filter (before this date).</param>
/// <param name="SearchContent">Whether to search file contents instead of just names.</param>
/// <param name="UseRegex">Whether to treat the pattern as a regular expression.</param>
public record SearchQuery(
    string Root,
    string Pattern,
    bool IncludeHidden = false,
    long? MinSizeBytes = null,
    long? MaxSizeBytes = null,
    DateTime? ModifiedAfter = null,
    DateTime? ModifiedBefore = null,
    bool SearchContent = false,
    bool UseRegex = false);

/// <summary>
/// Service for performing file and content searches.
/// </summary>
public interface ISearchService
{
    /// <summary>
    /// Performs a search based on the provided query.
    /// </summary>
    /// <param name="query">The search query criteria.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>An async enumerable of matching file items.</returns>
    IAsyncEnumerable<FileItem> SearchAsync(SearchQuery query, CancellationToken ct = default);
    
    /// <summary>
    /// Cancels the currently running search operation.
    /// </summary>
    void CancelCurrentSearch();
}

// ── Thumbnail Service ─────────────────────────────────────────────────────────
/// <summary>
/// Service for generating and caching file thumbnails.
/// </summary>
public interface IThumbnailService
{
    /// <summary>
    /// Gets a thumbnail for the specified file.
    /// </summary>
    /// <param name="path">The file path.</param>
    /// <param name="size">The desired thumbnail size.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A thumbnail image object or null if not available.</returns>
    Task<object?> GetThumbnailAsync(string path, int size = 96, CancellationToken ct = default);
    
    /// <summary>
    /// Invalidates the cached thumbnail for the specified path.
    /// </summary>
    /// <param name="path">The file path to invalidate.</param>
    void InvalidateCache(string path);
    
    /// <summary>
    /// Clears all cached thumbnails.
    /// </summary>
    void PurgeCache();
    
    /// <summary>
    /// Gets the current size of the thumbnail cache in bytes.
    /// </summary>
    long CacheSizeBytes { get; }
}

// ── Clipboard Service ─────────────────────────────────────────────────────────
/// <summary>
/// Types of clipboard operations.
/// </summary>
public enum ClipboardAction 
{ 
    /// <summary>Files should be copied.</summary>
    Copy, 
    /// <summary>Files should be cut (moved).</summary>
    Cut 
}

/// <summary>
/// Service for managing clipboard operations for files.
/// </summary>
public interface IClipboardService
{
    /// <summary>
    /// Gets the pending clipboard action (copy or cut).
    /// </summary>
    ClipboardAction? PendingAction { get; }
    
    /// <summary>
    /// Gets the list of file paths currently on the clipboard.
    /// </summary>
    IReadOnlyList<string> PendingPaths { get; }
    
    /// <summary>
    /// Sets files on the clipboard with the specified action.
    /// </summary>
    /// <param name="paths">The file paths to place on the clipboard.</param>
    /// <param name="action">The action to perform (copy or cut).</param>
    void SetFiles(IEnumerable<string> paths, ClipboardAction action);
    
    /// <summary>
    /// Pastes files from the clipboard to the specified destination.
    /// </summary>
    /// <param name="destination">The destination directory.</param>
    /// <param name="fs">The file system provider to use.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True if the paste was successful, false otherwise.</returns>
    Task<bool> PasteAsync(string destination, IFileSystemProvider fs, CancellationToken ct = default);
    
    /// <summary>
    /// Clears the clipboard.
    /// </summary>
    void Clear();
}

// ── Bookmark Service ──────────────────────────────────────────────────────────
/// <summary>
/// Service for managing user bookmarks (favorites).
/// </summary>
public interface IBookmarkService
{
    /// <summary>
    /// Gets the list of all bookmarks.
    /// </summary>
    IReadOnlyList<BookmarkItem> Bookmarks { get; }
    
    /// <summary>
    /// Adds a new bookmark.
    /// </summary>
    /// <param name="item">The bookmark item to add.</param>
    Task AddAsync(BookmarkItem item);
    
    /// <summary>
    /// Removes a bookmark by path.
    /// </summary>
    /// <param name="path">The path of the bookmark to remove.</param>
    Task RemoveAsync(string path);
    
    /// <summary>
    /// Moves a bookmark to a new position.
    /// </summary>
    /// <param name="path">The path of the bookmark to move.</param>
    /// <param name="newIndex">The new index position.</param>
    Task MoveAsync(string path, int newIndex);
    
    /// <summary>
    /// Loads bookmarks from storage.
    /// </summary>
    Task<IReadOnlyList<BookmarkItem>> LoadAsync();
    
    /// <summary>
    /// Saves bookmarks to storage.
    /// </summary>
    Task SaveAsync();
    
    /// <summary>
    /// Event raised when the bookmarks collection changes.
    /// </summary>
    event EventHandler BookmarksChanged;
}

// ── Recent Files Service ──────────────────────────────────────────────────────
/// <summary>
/// Service for tracking recently accessed files and folders.
/// </summary>
public interface IRecentFilesService
{
    /// <summary>
    /// Gets the list of recently accessed file items.
    /// </summary>
    IReadOnlyList<FileItem> RecentItems { get; }
    
    /// <summary>
    /// Gets the list of recently accessed file paths.
    /// </summary>
    IReadOnlyList<string> RecentPaths { get; }
    
    /// <summary>
    /// Records access to a file or folder.
    /// </summary>
    /// <param name="path">The path that was accessed.</param>
    void RecordAccess(string path);
    
    /// <summary>
    /// Removes a path from the recent items list.
    /// </summary>
    /// <param name="path">The path to remove.</param>
    void Remove(string path);
    
    /// <summary>
    /// Clears all recent items.
    /// </summary>
    void Clear();
    
    /// <summary>
    /// Event raised when the recent items collection changes.
    /// </summary>
    event EventHandler RecentChanged;
}

// ── Update Service ────────────────────────────────────────────────────────────
/// <summary>
/// Information about an available application update.
/// </summary>
/// <param name="Version">The version number of the update.</param>
/// <param name="ReleaseNotes">Release notes for the update.</param>
/// <param name="SizeBytes">Size of the update in bytes.</param>
/// <param name="DownloadUrl">URL to download the update.</param>
public record UpdateInfo(string Version, string ReleaseNotes, long SizeBytes, string DownloadUrl);

/// <summary>
/// Service for checking and applying application updates.
/// </summary>
public interface IUpdateService
{
    /// <summary>
    /// Checks for available updates.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Update information if an update is available, null otherwise.</returns>
    Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken ct = default);
    
    /// <summary>
    /// Downloads and applies an update.
    /// </summary>
    /// <param name="info">The update information.</param>
    /// <param name="progress">Progress reporter for the download.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task representing the update operation.</returns>
    Task DownloadAndApplyAsync(UpdateInfo info, IProgress<double>? progress = null,
        CancellationToken ct = default);
}

// ── Settings Service ──────────────────────────────────────────────────────────
/// <summary>
/// Service for managing application settings.
/// </summary>
public interface ISettingsService
{
    /// <summary>
    /// Gets a setting value.
    /// </summary>
    /// <typeparam name="T">The type of the setting.</typeparam>
    /// <param name="key">The setting key.</param>
    /// <param name="defaultValue">Default value if the setting doesn't exist.</param>
    /// <returns>The setting value or default.</returns>
    T Get<T>(string key, T defaultValue = default!);
    
    /// <summary>
    /// Sets a setting value.
    /// </summary>
    /// <typeparam name="T">The type of the setting.</typeparam>
    /// <param name="key">The setting key.</param>
    /// <param name="value">The setting value.</param>
    void Set<T>(string key, T value);
    
    /// <summary>
    /// Loads settings from storage.
    /// </summary>
    Task LoadAsync();
    
    /// <summary>
    /// Saves settings to storage.
    /// </summary>
    Task SaveAsync();
}

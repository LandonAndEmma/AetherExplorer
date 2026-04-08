using AetherExplorer.Core.Models;

namespace AetherExplorer.Core.Interfaces;

// ── Theme Service ─────────────────────────────────────────────────────────────
public interface IThemeService
{
    string CurrentTheme { get; }
    IReadOnlyList<string> AvailableThemes { get; }
    Task LoadThemeAsync(string themeName);
    Task LoadCustomThemeAsync(string axamlFilePath);
    event EventHandler<string> ThemeChanged;
}

// ── Search Service ────────────────────────────────────────────────────────────
public record SearchQuery(
    string Root,
    string Pattern,
    bool IncludeHidden  = false,
    long?  MinSizeBytes = null,
    long?  MaxSizeBytes = null,
    DateTime? ModifiedAfter = null,
    DateTime? ModifiedBefore = null,
    bool SearchContent  = false,
    bool UseRegex       = false);

public interface ISearchService
{
    IAsyncEnumerable<FileItem> SearchAsync(SearchQuery query, CancellationToken ct = default);
    void CancelCurrentSearch();
}

// ── Thumbnail Service ─────────────────────────────────────────────────────────
public interface IThumbnailService
{
    Task<object?> GetThumbnailAsync(string path, int size = 96, CancellationToken ct = default);
    void InvalidateCache(string path);
    void PurgeCache();
    long CacheSizeBytes { get; }
}

// ── Clipboard Service ─────────────────────────────────────────────────────────
public enum ClipboardAction { Copy, Cut }

public interface IClipboardService
{
    ClipboardAction? PendingAction { get; }
    IReadOnlyList<string> PendingPaths { get; }
    void SetFiles(IEnumerable<string> paths, ClipboardAction action);
    Task<bool> PasteAsync(string destination, IFileSystemProvider fs, CancellationToken ct = default);
    void Clear();
}

// ── Bookmark Service ──────────────────────────────────────────────────────────
public interface IBookmarkService
{
    IReadOnlyList<BookmarkItem> Bookmarks { get; }
    Task AddAsync(BookmarkItem item);
    Task RemoveAsync(string path);
    Task MoveAsync(string path, int newIndex);
    Task<IReadOnlyList<BookmarkItem>> LoadAsync();
    Task SaveAsync();
    event EventHandler BookmarksChanged;
}

// ── Recent Files Service ──────────────────────────────────────────────────────
public interface IRecentFilesService
{
    IReadOnlyList<FileItem> RecentItems { get; }
    IReadOnlyList<string>   RecentPaths  { get; }
    void RecordAccess(string path);
    void Remove(string path);
    void Clear();
    event EventHandler RecentChanged;
}

// ── Update Service ────────────────────────────────────────────────────────────
public record UpdateInfo(string Version, string ReleaseNotes, long SizeBytes, string DownloadUrl);

public interface IUpdateService
{
    Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken ct = default);
    Task DownloadAndApplyAsync(UpdateInfo info, IProgress<double>? progress = null,
        CancellationToken ct = default);
}

// ── Settings Service ──────────────────────────────────────────────────────────
public interface ISettingsService
{
    T Get<T>(string key, T defaultValue = default!);
    void Set<T>(string key, T value);
    Task LoadAsync();
    Task SaveAsync();
}

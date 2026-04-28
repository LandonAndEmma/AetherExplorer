using AetherExplorer.Core.Models;
namespace AetherExplorer.Core.Interfaces;
public interface IThemeService
{
    string CurrentTheme { get; }
    IReadOnlyList<string> AvailableThemes { get; }
    bool IsDarkMode { get; set; }
    Task LoadThemeAsync(string themeName);
    Task LoadCustomThemeAsync(string axamlFilePath);
    void DetectSystemTheme();
    void ToggleTheme();
    string GetSymbolicIconColor();
    event EventHandler<string> ThemeChanged;
}
public record SearchQuery(string Root, string Pattern, bool IncludeHidden = false, long? MinSizeBytes = null,
    long? MaxSizeBytes = null, DateTime? ModifiedAfter = null, DateTime? ModifiedBefore = null,
    bool SearchContent = false, bool UseRegex = false);
public interface ISearchService
{
    IAsyncEnumerable<FileItem> SearchAsync(SearchQuery query, CancellationToken ct = default);
    void CancelCurrentSearch();
}
public interface IThumbnailService
{
    Task<object?> GetThumbnailAsync(string path, int size = 96, CancellationToken ct = default);
}
public enum ClipboardAction { Copy, Cut }
public interface IClipboardService
{
    ClipboardAction? PendingAction { get; }
    IReadOnlyList<string> PendingPaths { get; }
    void SetFiles(IEnumerable<string> paths, ClipboardAction action);
    Task<bool> PasteAsync(string destination, IFileSystemProvider fs, CancellationToken ct = default);
    void Clear();
}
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
public interface IRecentFilesService
{
    IReadOnlyList<FileItem> RecentItems { get; }
    IReadOnlyList<string> RecentPaths { get; }
    void RecordAccess(string path);
    void Remove(string path);
    void Clear();
    event EventHandler RecentChanged;
}
public interface ISettingsService
{
    T Get<T>(string key, T defaultValue = default!);
    void Set<T>(string key, T value);
    Task LoadAsync();
    Task SaveAsync();
}

using System.Text.Json;
using AetherExplorer.Core.Interfaces;
using AetherExplorer.Core.Models;
using Microsoft.Extensions.Logging;

namespace AetherExplorer.Infrastructure;

// ── Settings Service ──────────────────────────────────────────────────────────
public sealed class JsonSettingsService : ISettingsService
{
    private Dictionary<string, JsonElement> _data = [];
    private readonly string _path;

    public JsonSettingsService()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AetherExplorer");
        Directory.CreateDirectory(dir);
        _path = Path.Combine(dir, "settings.json");
    }

    public T Get<T>(string key, T defaultValue = default!)
    {
        if (_data.TryGetValue(key, out var el))
        {
            try { return el.Deserialize<T>() ?? defaultValue; }
            catch { }
        }
        return defaultValue;
    }

    public void Set<T>(string key, T value)
    {
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(value));
        _data[key] = doc.RootElement.Clone();
    }

    public async Task LoadAsync()
    {
        if (!File.Exists(_path)) return;
        var json = await File.ReadAllTextAsync(_path);
        _data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json) ?? [];
    }

    public async Task SaveAsync()
    {
        var json = JsonSerializer.Serialize(_data, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(_path, json);
    }
}

// ── Clipboard Service ──────────────────────────────────────────────────────────
public sealed class ClipboardService : IClipboardService
{
    public ClipboardAction? PendingAction { get; private set; }
    public IReadOnlyList<string> PendingPaths { get; private set; } = [];

    public void SetFiles(IEnumerable<string> paths, ClipboardAction action)
    {
        PendingAction = action;
        PendingPaths  = paths.ToList();
    }

    public async Task<bool> PasteAsync(string destination, IFileSystemProvider fs, CancellationToken ct = default)
    {
        if (PendingAction is null || PendingPaths.Count == 0) return false;

        if (PendingAction == ClipboardAction.Copy)
            await fs.CopyAsync(PendingPaths, destination, null, null, ct);
        else
            await fs.MoveAsync(PendingPaths, destination, null, null, ct);

        if (PendingAction == ClipboardAction.Cut) Clear();
        return true;
    }

    public void Clear() { PendingAction = null; PendingPaths = []; }
}

// ── Bookmark Service ───────────────────────────────────────────────────────────
public sealed class BookmarkService : IBookmarkService
{
    private readonly List<BookmarkItem> _items = [];
    private readonly string _path;

    public event EventHandler? BookmarksChanged;
    public IReadOnlyList<BookmarkItem> Bookmarks => _items.AsReadOnly();

    public BookmarkService()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AetherExplorer");
        Directory.CreateDirectory(dir);
        _path = Path.Combine(dir, "bookmarks.json");
    }

    public Task AddAsync(BookmarkItem item)
    {
        _items.Add(item);
        BookmarksChanged?.Invoke(this, EventArgs.Empty);
        return SaveAsync();
    }

    public Task RemoveAsync(string path)
    {
        _items.RemoveAll(b => b.Path == path);
        BookmarksChanged?.Invoke(this, EventArgs.Empty);
        return SaveAsync();
    }

    public Task MoveAsync(string path, int newIndex)
    {
        var item = _items.FirstOrDefault(b => b.Path == path);
        if (item is null) return Task.CompletedTask;
        _items.Remove(item);
        _items.Insert(Math.Clamp(newIndex, 0, _items.Count), item);
        BookmarksChanged?.Invoke(this, EventArgs.Empty);
        return SaveAsync();
    }

    public async Task<IReadOnlyList<BookmarkItem>> LoadAsync()
    {
        _items.Clear();
        if (!File.Exists(_path)) { AddDefaults(); return Bookmarks; }
        var json = await File.ReadAllTextAsync(_path);
        var loaded = JsonSerializer.Deserialize<List<BookmarkItem>>(json);
        if (loaded is not null) _items.AddRange(loaded);
        return Bookmarks;
    }

    public Task SaveAsync()
    {
        var json = JsonSerializer.Serialize(_items, new JsonSerializerOptions { WriteIndented = true });
        return File.WriteAllTextAsync(_path, json);
    }

    private void AddDefaults()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        _items.AddRange([
            new BookmarkItem { Label = "Home",      Path = home,
                IconKey = "folder-home",   IsPinned = true },
            new BookmarkItem { Label = "Desktop",   Path = Path.Combine(home, "Desktop"),
                IconKey = "folder-desktop", IsPinned = true },
            new BookmarkItem { Label = "Downloads", Path = Path.Combine(home, "Downloads"),
                IconKey = "folder-download", IsPinned = true },
            new BookmarkItem { Label = "Documents", Path = Path.Combine(home, "Documents"),
                IconKey = "folder-documents", IsPinned = true },
            new BookmarkItem { Label = "Pictures",  Path = Path.Combine(home, "Pictures"),
                IconKey = "folder-pictures", IsPinned = true },
            new BookmarkItem { Label = "Music",     Path = Path.Combine(home, "Music"),
                IconKey = "folder-music", IsPinned = true },
            new BookmarkItem { Label = "Videos",    Path = Path.Combine(home, "Videos"),
                IconKey = "folder-videos", IsPinned = true },
        ]);
    }
}

// ── Recent Files Service ───────────────────────────────────────────────────────
public sealed class RecentFilesService : IRecentFilesService
{
    private readonly LinkedList<string> _recentPaths = new();
    private const int MaxItems = 50;

    public event EventHandler? RecentChanged;

    public IReadOnlyList<FileItem> RecentItems =>
        _recentPaths.Select(p => new FileItem
        {
            FullPath = p,
            Name     = Path.GetFileName(p),
            IsDirectory = Directory.Exists(p),
        }).ToList();

    public IReadOnlyList<string> RecentPaths => [.. _recentPaths];

    public void RecordAccess(string path)
    {
        _recentPaths.Remove(path);
        _recentPaths.AddFirst(path);
        while (_recentPaths.Count > MaxItems) _recentPaths.RemoveLast();
        RecentChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Remove(string path)
    {
        _recentPaths.Remove(path);
        RecentChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        _recentPaths.Clear();
        RecentChanged?.Invoke(this, EventArgs.Empty);
    }
}

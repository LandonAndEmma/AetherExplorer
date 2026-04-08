using AetherExplorer.Core.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace AetherExplorer.Infrastructure.Thumbnails;

/// <summary>
/// Generates and caches file thumbnails using Skia (via SkiaSharp) on background threads.
/// Cache is persisted to SQLite to survive app restarts.
/// Implements an LRU eviction policy to cap memory usage.
/// </summary>
public sealed class ThumbnailService : IThumbnailService, IDisposable
{
    private readonly ILogger<ThumbnailService> _log;
    private readonly SemaphoreSlim _throttle = new(Environment.ProcessorCount, Environment.ProcessorCount);
    private readonly LinkedList<string> _lruOrder = [];
    private readonly Dictionary<string, (object Thumbnail, int Size, LinkedListNode<string> Node)> _cache = [];
    private const int MaxCacheEntries = 1_000;
    private SqliteConnection? _db;

    public long CacheSizeBytes { get; private set; }

    public ThumbnailService(ILogger<ThumbnailService> log)
    {
        _log = log;
        InitDatabase();
    }

    private void InitDatabase()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AetherExplorer");
        Directory.CreateDirectory(dir);
        var dbPath = Path.Combine(dir, "thumbnails.db");
        _db = new SqliteConnection($"Data Source={dbPath}");
        _db.Open();
        using var cmd = _db.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Thumbnails (
                Path    TEXT PRIMARY KEY,
                Size    INTEGER,
                Data    BLOB,
                Accessed INTEGER
            );
            """;
        cmd.ExecuteNonQuery();
    }

    public async Task<object?> GetThumbnailAsync(string path, int size = 96, CancellationToken ct = default)
    {
        var cacheKey = $"{path}:{size}";

        // L1: In-memory LRU
        lock (_cache)
        {
            if (_cache.TryGetValue(cacheKey, out var cached))
            {
                _lruOrder.Remove(cached.Node);
                _lruOrder.AddFirst(cached.Node);
                return cached.Thumbnail;
            }
        }

        // L2: SQLite disk cache
        var fromDb = await LoadFromDatabaseAsync(path, size, ct);
        if (fromDb is not null)
        {
            AddToMemoryCache(cacheKey, fromDb, size);
            return fromDb;
        }

        // L3: Generate on background thread
        await _throttle.WaitAsync(ct);
        try
        {
            var generated = await Task.Run(() => GenerateThumbnail(path, size), ct);
            if (generated is not null)
            {
                AddToMemoryCache(cacheKey, generated, size);
                await SaveToDatabaseAsync(path, size, generated, ct);
            }
            return generated;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogWarning(ex, "Thumbnail generation failed for {Path}", path);
            return null;
        }
        finally
        {
            _throttle.Release();
        }
    }

    private static object? GenerateThumbnail(string path, int size)
    {
        // Image thumbnails via SkiaSharp
        var ext = Path.GetExtension(path).ToLowerInvariant();
        bool isImage = ext is ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".webp";

        if (!isImage || !File.Exists(path)) return null;

        using var codec = SkiaSharp.SKCodec.Create(path);
        if (codec is null) return null;

        var info = new SkiaSharp.SKImageInfo(size, size);
        using var bitmap = new SkiaSharp.SKBitmap(info);
        if (codec.GetPixels(info, bitmap.GetPixels()) != SkiaSharp.SKCodecResult.Success)
            return null;

        // Return as raw PNG bytes — the UI layer converts to Avalonia Bitmap
        using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
        using var data  = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 90);
        return data.ToArray();
    }

    private async Task<object?> LoadFromDatabaseAsync(string path, int size, CancellationToken ct)
    {
        if (_db is null) return null;
        try
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT Data FROM Thumbnails WHERE Path=@p AND Size=@s";
            cmd.Parameters.AddWithValue("@p", path);
            cmd.Parameters.AddWithValue("@s", size);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
                return (byte[])reader["Data"];
        }
        catch (Exception ex) { _log.LogWarning(ex, "DB thumbnail read error"); }
        return null;
    }

    private async Task SaveToDatabaseAsync(string path, int size, object data, CancellationToken ct)
    {
        if (_db is null || data is not byte[] bytes) return;
        try
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = """
                INSERT OR REPLACE INTO Thumbnails (Path, Size, Data, Accessed)
                VALUES (@p, @s, @d, @a)
                """;
            cmd.Parameters.AddWithValue("@p", path);
            cmd.Parameters.AddWithValue("@s", size);
            cmd.Parameters.AddWithValue("@d", bytes);
            cmd.Parameters.AddWithValue("@a", DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (Exception ex) { _log.LogWarning(ex, "DB thumbnail write error"); }
    }

    private void AddToMemoryCache(string key, object thumb, int size)
    {
        lock (_cache)
        {
            if (_cache.ContainsKey(key)) return;

            // Evict LRU if at capacity
            while (_cache.Count >= MaxCacheEntries && _lruOrder.Last is not null)
            {
                var evictKey = _lruOrder.Last.Value;
                _lruOrder.RemoveLast();
                _cache.Remove(evictKey);
            }

            var node = _lruOrder.AddFirst(key);
            _cache[key] = (thumb, size, node);
            CacheSizeBytes += thumb is byte[] b ? b.Length : size * size * 4;
        }
    }

    public void InvalidateCache(string path)
    {
        lock (_cache)
        {
            var keysToRemove = _cache.Keys.Where(k => k.StartsWith(path + ":")).ToList();
            foreach (var k in keysToRemove)
            {
                _lruOrder.Remove(_cache[k].Node);
                _cache.Remove(k);
            }
        }
    }

    public void PurgeCache()
    {
        lock (_cache) { _cache.Clear(); _lruOrder.Clear(); CacheSizeBytes = 0; }
    }

    public void Dispose()
    {
        _throttle.Dispose();
        _db?.Close();
        _db?.Dispose();
    }
}

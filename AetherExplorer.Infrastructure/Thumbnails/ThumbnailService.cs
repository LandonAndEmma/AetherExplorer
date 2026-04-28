using AetherExplorer.Core.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using SkiaSharp;
namespace AetherExplorer.Infrastructure.Thumbnails;
public sealed class ThumbnailService : IThumbnailService, IDisposable
{
    private readonly ILogger<ThumbnailService> _log;
    private readonly MemoryCache _cache;
    private readonly SemaphoreSlim _throttle;
    private const int MaxCacheEntries = 500;
    public ThumbnailService(ILogger<ThumbnailService> log)
    {
        _log = log;
        _throttle = new SemaphoreSlim(Environment.ProcessorCount, Environment.ProcessorCount);
        _cache = new MemoryCache(new MemoryCacheOptions
        {
            SizeLimit = MaxCacheEntries,
            CompactionPercentage = 0.25
        });
    }
    public async Task<object?> GetThumbnailAsync(string path, int size = 96, CancellationToken ct = default)
    {
        var cacheKey = $"{path}:{size}";
        if (_cache.TryGetValue(cacheKey, out var cached))
            return cached;
        await _throttle.WaitAsync(ct);
        try
        {
            var generated = await Task.Run(() => GenerateThumbnail(path, size), ct);
            if (generated is not null)
            {
                var options = new MemoryCacheEntryOptions()
                    .SetSize(1)
                    .SetAbsoluteExpiration(TimeSpan.FromMinutes(10));
                _cache.Set(cacheKey, generated, options);
            }
            return generated;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogDebug("Thumbnail generation failed for {Path}: {Error}", path, ex.Message);
            return null;
        }
        finally
        {
            _throttle.Release();
        }
    }
    private static byte[]? GenerateThumbnail(string path, int size)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext is not (".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".webp") || !File.Exists(path))
            return null;
        using var codec = SKCodec.Create(path);
        if (codec is null) return null;
        var info = new SKImageInfo(size, size);
        using var bitmap = new SKBitmap(info);
        if (codec.GetPixels(info, bitmap.GetPixels()) != SKCodecResult.Success)
            return null;
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 85);
        return data.ToArray();
    }
    public void Dispose()
    {
        _throttle.Dispose();
        _cache.Dispose();
    }
}

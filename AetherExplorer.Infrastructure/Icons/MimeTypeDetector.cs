using Microsoft.Extensions.Logging;
namespace AetherExplorer.Infrastructure.Icons;
public sealed class MimeTypeDetector(ILogger? log = null)
{
    private readonly ILogger? _log = log;
    private readonly Dictionary<string, string> _cache = [];
    private static readonly Dictionary<string, string> CommonTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".txt"] = "text/plain", [".md"] = "text/markdown", [".py"] = "text/x-python",
        [".js"] = "text/javascript", [".ts"] = "text/typescript", [".sh"] = "text/x-shellscript",
        [".cs"] = "text/x-csharp", [".cpp"] = "text/x-c++", [".c"] = "text/x-c", [".h"] = "text/x-c",
        [".rs"] = "text/x-rust", [".go"] = "text/x-go", [".rb"] = "text/x-ruby",
        [".php"] = "text/x-php", [".java"] = "text/x-java", [".json"] = "application/json",
        [".xml"] = "text/xml", [".yaml"] = "text/yaml", [".yml"] = "text/yaml",
        [".toml"] = "text/toml", [".ini"] = "text/plain", [".conf"] = "text/plain",
        [".log"] = "text/plain", [".csv"] = "text/csv", [".html"] = "text/html",
        [".htm"] = "text/html", [".css"] = "text/css", [".scss"] = "text/x-scss",
        [".less"] = "text/x-less", [".pdf"] = "application/pdf", [".zip"] = "application/zip",
        [".tar"] = "application/x-tar", [".gz"] = "application/gzip", [".bz2"] = "application/x-bzip2",
        [".xz"] = "application/x-xz", [".7z"] = "application/x-7z-compressed", [".rar"] = "application/x-rar-compressed",
        [".png"] = "image/png", [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif", [".bmp"] = "image/bmp", [".webp"] = "image/webp",
        [".svg"] = "image/svg+xml", [".ico"] = "image/x-icon", [".mp4"] = "video/mp4",
        [".mkv"] = "video/x-matroska", [".avi"] = "video/x-msvideo", [".mov"] = "video/quicktime",
        [".webm"] = "video/webm", [".mp3"] = "audio/mpeg", [".flac"] = "audio/flac",
        [".ogg"] = "audio/ogg", [".wav"] = "audio/x-wav", [".aac"] = "audio/aac",
        [".m4a"] = "audio/mp4", [".wma"] = "audio/x-ms-wma", [".opus"] = "audio/opus",
        [".deb"] = "application/vnd.debian.binary-package", [".rpm"] = "application/x-rpm",
        [".AppImage"] = "application/x-executable", [".appimage"] = "application/x-executable",
        [".exe"] = "application/x-msdos-program", [".msi"] = "application/x-msi",
        [".apk"] = "application/vnd.android.package-archive", [".iso"] = "application/x-iso9660-image",
        [".img"] = "application/x-raw-disk-image", [".vmdk"] = "application/x-vmdk",
        [".qcow2"] = "application/x-qemu-disk", [".vdi"] = "application/x-virtualbox-vdi",
        [".sql"] = "text/x-sql", [".db"] = "application/x-sqlite3",
        [".sqlite"] = "application/x-sqlite3", [".sqlite3"] = "application/x-sqlite3",
    };
    public Task<string> GetMimeTypeAsync(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
            return Task.FromResult("application/octet-stream");
        var ext = Path.GetExtension(filePath);
        if (Directory.Exists(filePath))
            return Task.FromResult("inode/directory");
        if (!File.Exists(filePath))
            return Task.FromResult("application/octet-stream");
        lock (_cache)
        {
            if (_cache.TryGetValue(filePath, out var cached))
                return Task.FromResult(cached);
        }
        var mimeType = GetMimeTypeFromExtension(ext);
        lock (_cache)
        {
            if (_cache.Count > 10000)
                _cache.Clear();
            _cache[filePath] = mimeType;
        }
        return Task.FromResult(mimeType);
    }
    private static string GetMimeTypeFromExtension(string ext)
    {
        if (CommonTypes.TryGetValue(ext, out var mime))
            return mime;
        return "application/octet-stream";
    }
    public void InvalidateCache(string filePath)
    {
        lock (_cache)
            _cache.Remove(filePath);
    }
    public void ClearCache()
    {
        lock (_cache)
            _cache.Clear();
    }
}

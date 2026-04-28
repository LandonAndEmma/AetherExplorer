using System.Diagnostics;
using AetherExplorer.Core.Interfaces;
using Microsoft.Extensions.Logging;
namespace AetherExplorer.Infrastructure.Icons;
public sealed class FreedesktopIconService : IIconService, IDisposable
{
    private readonly ILogger<FreedesktopIconService> _log;
    private readonly MimeTypeDetector _mimeDetector;
    private readonly IconThemeResolver _themeResolver;
    private readonly Dictionary<string, (string? IconPath, long Timestamp)> _iconCache = [];
    private readonly LinkedList<string> _lruOrder = [];
    private readonly SemaphoreSlim _cacheLock = new(1, 1);
    private readonly int _maxCacheSize = 2000;
    private FileSystemWatcher? _themeWatcher;
    public string CurrentTheme => _themeResolver.CurrentTheme;
    public FreedesktopIconService(ILogger<FreedesktopIconService> log)
    {
        _log = log;
        _mimeDetector = new MimeTypeDetector(log);
        _themeResolver = new IconThemeResolver(log);
        var detectedTheme = IconThemeResolver.DetectCurrentTheme();
        _themeResolver.CurrentTheme = detectedTheme;
        _log.LogInformation("Icon theme detected: {Theme}", detectedTheme);
        SetupThemeWatcher();
    }
    public async Task<string?> GetIconPathAsync(string filePath, int size = 48, bool preferSymbolic = false)
    {
        if (string.IsNullOrEmpty(filePath))
            return null;
        var cacheKey = $"{filePath}:{size}:{CurrentTheme}:{preferSymbolic}";
        var fileInfo = new FileInfo(filePath);
        var mtime = fileInfo.Exists ? fileInfo.LastWriteTimeUtc.Ticks : 0;
        await _cacheLock.WaitAsync();
        try
        {
            if (_iconCache.TryGetValue(cacheKey, out var cached) && cached.Timestamp == mtime)
            {
                _lruOrder.Remove(cacheKey);
                _lruOrder.AddFirst(cacheKey);
                return cached.IconPath;
            }
        }
        finally
        {
            _cacheLock.Release();
        }
        string? iconPath = null;
        try
        {
            iconPath = await ResolveIconPathInternal(filePath, size, preferSymbolic);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Icon resolution failed for {Path}", filePath);
        }
        await _cacheLock.WaitAsync();
        try
        {
            while (_iconCache.Count >= _maxCacheSize && _lruOrder.Last is not null)
            {
                var oldest = _lruOrder.Last.Value;
                _lruOrder.RemoveLast();
                _iconCache.Remove(oldest);
            }
            _iconCache[cacheKey] = (iconPath, mtime);
            _lruOrder.AddFirst(cacheKey);
        }
        finally
        {
            _cacheLock.Release();
        }
        return iconPath;
    }
    public string GetIconName(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
            return "text-x-generic";
        var fileName = Path.GetFileName(filePath);
        if (fileName == "core" || fileName.StartsWith("core."))
            return "application-x-core";
        if (fileName is ".git" or ".svn" or ".hg")
            return "folder-vcs";
        try
        {
            if (File.Exists(filePath) || Directory.Exists(filePath))
            {
                var attr = File.GetAttributes(filePath);
                if (attr.HasFlag(FileAttributes.ReparsePoint))
                {
                    if (Directory.Exists(filePath))
                        return "folder-symlink";
                    return "emblem-symbolic-link";
                }
            }
        }
        catch { }
        if (Directory.Exists(filePath))
        {
            return fileName switch
            {
                "Desktop" => "user-desktop",
                "Documents" => "folder-documents",
                "Downloads" => "folder-download",
                "Music" => "folder-music",
                "Pictures" => "folder-pictures",
                "Videos" => "folder-videos",
                "Templates" => "folder-templates",
                "Public" => "folder-publicshare",
                _ => "folder"
            };
        }
        return "text-x-generic";
    }
    public void InvalidateCache(string filePath)
    {
        _cacheLock.Wait();
        try
        {
            var keysToRemove = _iconCache.Keys.Where(k => k.StartsWith(filePath + ":")).ToList();
            foreach (var key in keysToRemove)
            {
                _iconCache.Remove(key);
                _lruOrder.Remove(key);
            }
        }
        finally
        {
            _cacheLock.Release();
        }
        _mimeDetector.InvalidateCache(filePath);
    }
    public void ClearCache()
    {
        _cacheLock.Wait();
        try
        {
            _iconCache.Clear();
            _lruOrder.Clear();
        }
        finally
        {
            _cacheLock.Release();
        }
        _mimeDetector.ClearCache();
    }
    private async Task<string?> ResolveIconPathInternal(string filePath, int size, bool preferSymbolic)
    {
        var mimeType = await _mimeDetector.GetMimeTypeAsync(filePath);
        var iconName = MimeTypeToIconName(mimeType, filePath);
        var iconPath = _themeResolver.ResolveIconPath(iconName, size, 1, preferSymbolic);
        if (iconPath is null)
        {
            var genericName = GetGenericIconName(mimeType);
            if (genericName != iconName)
                iconPath = _themeResolver.ResolveIconPath(genericName, size, 1, preferSymbolic);
        }
        return iconPath;
    }
    private string MimeTypeToIconName(string mimeType, string filePath)
    {
        var fileName = Path.GetFileName(filePath);
        if (fileName == "core" || fileName.StartsWith("core."))
            return "application-x-core";
        if (!mimeType.StartsWith("inode/"))
        {
            try
            {
                var mode = File.GetUnixFileMode(filePath);
                if (mode.HasFlag(UnixFileMode.UserExecute) ||
                    mode.HasFlag(UnixFileMode.GroupExecute) ||
                    mode.HasFlag(UnixFileMode.OtherExecute))
                {
                    return "application-x-executable";
                }
            }
            catch { }
        }
        try
        {
            var attr = File.GetAttributes(filePath);
            if (attr.HasFlag(FileAttributes.ReparsePoint))
            {
                if (mimeType == "inode/directory")
                    return "folder-symlink";
                return "emblem-symbolic-link";
            }
        }
        catch { }
        return mimeType switch
        {
            "inode/directory" => GetDirectoryIconName(filePath),
            "inode/symlink" => "emblem-symbolic-link",
            "text/plain" => "text-x-generic",
            "text/html" => "text-html",
            "text/xml" => "text-xml",
            "text/x-python" => "text-x-python",
            "text/x-python3" => "text-x-python",
            "text/x-script.python" => "text-x-python",
            "text/x-c" => "text-x-c",
            "text/x-c++" => "text-x-c++",
            "text/x-java" => "text-x-java",
            "text/x-csharp" => "text-x-csharp",
            "text/x-script.sh" => "text-x-script",
            "text/markdown" => "text-x-markdown",
            "application/pdf" => "application-pdf",
            "application/zip" => "package-x-generic",
            "application/x-tar" => "package-x-generic",
            "application/gzip" => "package-x-generic",
            "application/x-7z-compressed" => "package-x-generic",
            "application/x-rar" => "package-x-generic",
            "application/x-bzip" => "package-x-generic",
            "application/x-deb" => "application-x-deb",
            "application/x-rpm" => "application-x-rpm",
            "application/x-appimage" => "application-x-executable",
            "application/x-executable" => "application-x-executable",
            "application/x-shellscript" => "text-x-script",
            "application/json" => "application-json",
            "image/png" => "image-png",
            "image/jpeg" => "image-jpeg",
            "image/gif" => "image-gif",
            "image/svg+xml" => "image-svg+xml",
            "image/webp" => "image-webp",
            "image/bmp" => "image-x-bmp",
            "video/mp4" => "video-mp4",
            "video/x-matroska" => "video-x-matroska",
            "video/avi" => "video-x-generic",
            "video/quicktime" => "video-x-generic",
            "audio/mpeg" => "audio-mpeg",
            "audio/flac" => "audio-x-flac",
            "audio/ogg" => "audio-x-generic",
            "audio/x-wav" => "audio-x-wav",
            _ => GetIconFromPartialMime(mimeType)
        };
    }
    private string GetDirectoryIconName(string filePath)
    {
        var name = Path.GetFileName(filePath);
        return name switch
        {
            "Desktop" or "desktop" => "user-desktop",
            "Documents" or "documents" => "folder-documents",
            "Downloads" or "downloads" => "folder-download",
            "Music" or "music" => "folder-music",
            "Pictures" or "pictures" or "Photos" or "photos" => "folder-pictures",
            "Videos" or "videos" or "Movies" or "movies" => "folder-videos",
            "Templates" or "templates" => "folder-templates",
            "Public" or "public" or "PublicShare" => "folder-publicshare",
            ".git" or ".svn" or ".hg" => "folder-vcs",
            "home" or "Home" or "~" => "user-home",
            _ => "folder"
        };
    }
    private string GetGenericIconName(string mimeType)
    {
        if (mimeType.StartsWith("image/"))
            return "image-x-generic";
        if (mimeType.StartsWith("video/"))
            return "video-x-generic";
        if (mimeType.StartsWith("audio/"))
            return "audio-x-generic";
        if (mimeType.StartsWith("text/"))
            return "text-x-generic";
        if (mimeType.Contains("compressed") || mimeType.Contains("archive") || mimeType.Contains("zip"))
            return "package-x-generic";
        return "application-x-generic";
    }
    private string GetIconFromPartialMime(string mimeType)
    {
        var parts = mimeType.Split('/');
        if (parts.Length < 2)
            return "application-x-generic";
        return parts[0] switch
        {
            "image" => "image-x-generic",
            "video" => "video-x-generic",
            "audio" => "audio-x-generic",
            "text" => "text-x-generic",
            "font" => "font-x-generic",
            _ => "application-x-generic"
        };
    }
    private void SetupThemeWatcher()
    {
        try
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var configPath = Path.Combine(home, ".config");
            if (Directory.Exists(configPath))
            {
                _themeWatcher = new FileSystemWatcher(configPath, "gtk-3.0")
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
                    IncludeSubdirectories = true
                };
                _themeWatcher.Changed += OnThemeChanged;
                _themeWatcher.Created += OnThemeChanged;
                _themeWatcher.EnableRaisingEvents = true;
            }
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Failed to set up theme watcher");
        }
    }
    private void OnThemeChanged(object sender, FileSystemEventArgs e)
    {
        try
        {
            if (e.FullPath.Contains("settings.ini") || e.FullPath.Contains("gtk.css"))
            {
                var newTheme = IconThemeResolver.DetectCurrentTheme();
                if (newTheme != _themeResolver.CurrentTheme)
                {
                    _log.LogInformation("Icon theme changed from {Old} to {New}", _themeResolver.CurrentTheme, newTheme);
                    _themeResolver.CurrentTheme = newTheme;
                    _themeResolver.RefreshThemeCache();
                    ClearCache();
                }
            }
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Error handling theme change");
        }
    }
    public void Dispose()
    {
        _themeWatcher?.Dispose();
        _cacheLock?.Dispose();
        _mimeDetector?.ClearCache();
    }
}

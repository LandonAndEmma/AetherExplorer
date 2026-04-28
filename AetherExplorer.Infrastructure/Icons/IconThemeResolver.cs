using System.Diagnostics;
using Microsoft.Extensions.Logging;
namespace AetherExplorer.Infrastructure.Icons;
public sealed class IconThemeResolver
{
    private readonly ILogger? _log;
    private readonly List<string> _iconBaseDirs;
    private string _currentTheme = "hicolor";
    private Dictionary<string, IconTheme>? _themeCache;
    public IconThemeResolver(ILogger? log = null)
    {
        _log = log;
        _iconBaseDirs = GetIconBaseDirectories();
        RefreshThemeCache();
    }
    public string CurrentTheme
    {
        get => _currentTheme;
        set
        {
            if (_currentTheme != value)
            {
                _currentTheme = value;
                RefreshThemeCache();
            }
        }
    }
    public string? ResolveIconPath(string iconName, int size, int scale = 1, bool preferSymbolic = false)
    {
        if (_themeCache is null || string.IsNullOrEmpty(iconName))
            return null;
        var themesToTry = GetThemeInheritanceChain(_currentTheme);
        foreach (var themeName in themesToTry)
        {
            if (_themeCache.TryGetValue(themeName, out var theme))
            {
                var path = FindIconInTheme(theme, iconName, size, scale, preferSymbolic);
                if (path is not null)
                    return path;
            }
        }
        if (_themeCache.TryGetValue("hicolor", out var hicolor))
        {
            var hicolorPath = FindIconInTheme(hicolor, iconName, size, scale, preferSymbolic);
            if (hicolorPath is not null)
                return hicolorPath;
        }
        return null;
    }
    public void RefreshThemeCache()
    {
        _themeCache = [];
        foreach (var baseDir in _iconBaseDirs)
        {
            if (!Directory.Exists(baseDir))
                continue;
            foreach (var themeDir in Directory.GetDirectories(baseDir))
            {
                var themeName = Path.GetFileName(themeDir);
                var indexPath = Path.Combine(themeDir, "index.theme");
                if (File.Exists(indexPath))
                {
                    try
                    {
                        var theme = ParseIndexTheme(indexPath, themeDir);
                        _themeCache[themeName] = theme;
                    }
                    catch (Exception ex)
                    {
                        _log?.LogWarning(ex, "Failed to parse theme: {Theme}", themeName);
                    }
                }
            }
        }
        if (!_themeCache.ContainsKey("hicolor"))
        {
            _themeCache["hicolor"] = new IconTheme
            {
                Name = "hicolor",
                Directories = ["48x48/apps", "48x48/mimetypes", "48x48/places", "48x48/devices"],
                DirectoryInfo = new Dictionary<string, IconDirectoryInfo>()
            };
        }
    }
    private List<string> GetThemeInheritanceChain(string themeName)
    {
        var result = new List<string>();
        var visited = new HashSet<string>();
        void AddThemeWithParents(string name)
        {
            if (visited.Contains(name) || !_themeCache!.ContainsKey(name))
                return;
            visited.Add(name);
            var theme = _themeCache[name];
            foreach (var parent in theme.Inherits)
            {
                AddThemeWithParents(parent);
            }
            result.Add(name);
        }
        AddThemeWithParents(themeName);
        if (!result.Contains("hicolor"))
            result.Add("hicolor");
        return result;
    }
    private string? FindIconInTheme(IconTheme theme, string iconName, int size, int scale, bool preferSymbolic)
    {
        var extensions = new[] { ".svg", ".png" };
        var symbolicName = iconName + "-symbolic";
        if (preferSymbolic)
        {
            foreach (var subdir in theme.Directories)
            {
                if (!subdir.Contains("symbolic", StringComparison.OrdinalIgnoreCase))
                    continue;
                var subdirPath = Path.Combine(theme.BasePath, subdir);
                if (!Directory.Exists(subdirPath))
                    continue;
                foreach (var ext in extensions)
                {
                    var iconPath = Path.Combine(subdirPath, symbolicName + ext);
                    if (File.Exists(iconPath))
                        return iconPath;
                }
                foreach (var ext in extensions)
                {
                    var iconPath = Path.Combine(subdirPath, iconName + ext);
                    if (File.Exists(iconPath))
                        return iconPath;
                }
            }
            foreach (var subdir in theme.Directories)
            {
                if (subdir.Contains("symbolic", StringComparison.OrdinalIgnoreCase))
                    continue;
                var subdirPath = Path.Combine(theme.BasePath, subdir);
                if (!Directory.Exists(subdirPath))
                    continue;
                foreach (var ext in extensions)
                {
                    var iconPath = Path.Combine(subdirPath, symbolicName + ext);
                    if (File.Exists(iconPath))
                        return iconPath;
                }
            }
            foreach (var subdir in theme.Directories)
            {
                if (!subdir.Contains("scalable", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (subdir.Contains("symbolic", StringComparison.OrdinalIgnoreCase))
                    continue;
                var subdirPath = Path.Combine(theme.BasePath, subdir);
                if (!Directory.Exists(subdirPath))
                    continue;
                foreach (var ext in extensions)
                {
                    var iconPath = Path.Combine(subdirPath, iconName + ext);
                    if (File.Exists(iconPath))
                        return iconPath;
                }
            }
        }
        else
        {
            foreach (var subdir in theme.Directories)
            {
                if (!subdir.Contains("scalable", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (subdir.Contains("symbolic", StringComparison.OrdinalIgnoreCase))
                    continue;
                var subdirPath = Path.Combine(theme.BasePath, subdir);
                if (!Directory.Exists(subdirPath))
                    continue;
                foreach (var ext in extensions)
                {
                    var iconPath = Path.Combine(subdirPath, iconName + ext);
                    if (File.Exists(iconPath))
                        return iconPath;
                }
            }
            foreach (var subdir in theme.Directories)
            {
                if (subdir.Contains("symbolic", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (subdir.Contains("scalable", StringComparison.OrdinalIgnoreCase))
                    continue;
                var subdirPath = Path.Combine(theme.BasePath, subdir);
                if (!Directory.Exists(subdirPath))
                    continue;
                foreach (var ext in extensions)
                {
                    var iconPath = Path.Combine(subdirPath, iconName + ext);
                    if (File.Exists(iconPath))
                        return iconPath;
                }
            }
            foreach (var subdir in theme.Directories)
            {
                if (!theme.DirectoryInfo.TryGetValue(subdir, out var dirInfo))
                    continue;
                if (subdir.Contains("symbolic", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!DirectoryMatchesSize(dirInfo, size, scale))
                    continue;
                var subdirPath = Path.Combine(theme.BasePath, subdir);
                if (!Directory.Exists(subdirPath))
                    continue;
                foreach (var ext in extensions)
                {
                    var iconPath = Path.Combine(subdirPath, iconName + ext);
                    if (File.Exists(iconPath))
                        return iconPath;
                }
            }
            foreach (var subdir in theme.Directories)
            {
                var subdirPath = Path.Combine(theme.BasePath, subdir);
                if (!Directory.Exists(subdirPath))
                    continue;
                foreach (var ext in extensions)
                {
                    var iconPath = Path.Combine(subdirPath, symbolicName + ext);
                    if (File.Exists(iconPath))
                        return iconPath;
                }
            }
        }
        foreach (var ext in extensions)
        {
            var iconPath = Path.Combine(theme.BasePath, iconName + ext);
            if (File.Exists(iconPath))
                return iconPath;
        }
        foreach (var ext in extensions)
        {
            var iconPath = Path.Combine(theme.BasePath, symbolicName + ext);
            if (File.Exists(iconPath))
                return iconPath;
        }
        return null;
    }
    private static bool DirectoryMatchesSize(IconDirectoryInfo dirInfo, int size, int scale)
    {
        var targetSize = size * scale;
        return dirInfo.Type switch
        {
            "Fixed" => dirInfo.Size == targetSize,
            "Scalable" => targetSize >= dirInfo.MinSize && targetSize <= dirInfo.MaxSize,
            "Threshold" => Math.Abs(dirInfo.Size - targetSize) < dirInfo.Threshold,
            _ => dirInfo.Size == targetSize
        };
    }
    private static IconTheme ParseIndexTheme(string indexPath, string themeDir)
    {
        var theme = new IconTheme
        {
            Name = Path.GetFileName(themeDir),
            BasePath = themeDir,
            Directories = [],
            Inherits = [],
            DirectoryInfo = []
        };
        var lines = File.ReadAllLines(indexPath);
        string currentSection = "";
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                continue;
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                currentSection = line[1..^1];
                continue;
            }
            var equalsIndex = line.IndexOf('=');
            if (equalsIndex < 0)
                continue;
            var key = line[..equalsIndex].Trim();
            var value = line[(equalsIndex + 1)..].Trim();
            if (currentSection == "Icon Theme")
            {
                switch (key)
                {
                    case "Directories":
                        theme.Directories = value.Split(',').Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToList();
                        break;
                    case "Inherits":
                        theme.Inherits = value.Split(',').Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToList();
                        break;
                }
            }
            else if (theme.Directories.Contains(currentSection))
            {
                if (!theme.DirectoryInfo.ContainsKey(currentSection))
                    theme.DirectoryInfo[currentSection] = new IconDirectoryInfo();
                var dirInfo = theme.DirectoryInfo[currentSection];
                switch (key)
                {
                    case "Size":
                        if (int.TryParse(value, out var size))
                            dirInfo.Size = size;
                        break;
                    case "Type":
                        dirInfo.Type = value;
                        break;
                    case "MinSize":
                        if (int.TryParse(value, out var minSize))
                            dirInfo.MinSize = minSize;
                        break;
                    case "MaxSize":
                        if (int.TryParse(value, out var maxSize))
                            dirInfo.MaxSize = maxSize;
                        break;
                    case "Threshold":
                        if (int.TryParse(value, out var threshold))
                            dirInfo.Threshold = threshold;
                        break;
                    case "Scale":
                        if (int.TryParse(value, out var scale))
                            dirInfo.Scale = scale;
                        break;
                }
            }
        }
        if (theme.Inherits.Count == 0 && theme.Name != "hicolor")
            theme.Inherits = ["hicolor"];
        return theme;
    }
    private static List<string> GetIconBaseDirectories()
    {
        var dirs = new List<string>();
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        dirs.Add(Path.Combine(home, ".icons"));
        dirs.Add(Path.Combine(home, ".local", "share", "icons"));
        dirs.Add("/usr/share/icons");
        dirs.Add("/usr/local/share/icons");
        return dirs.Where(Directory.Exists).ToList();
    }
    public static string DetectCurrentTheme()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "gsettings",
                Arguments = "get org.gnome.desktop.interface icon-theme",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = Process.Start(psi);
            if (process is not null)
            {
                var output = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit();
                if (process.ExitCode == 0 && !string.IsNullOrEmpty(output))
                {
                    return output.Trim('\'');
                }
            }
        }
        catch { }
        try
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var settingsPath = Path.Combine(home, ".config", "gtk-3.0", "settings.ini");
            if (File.Exists(settingsPath))
            {
                var lines = File.ReadAllLines(settingsPath);
                var inSettings = false;
                foreach (var line in lines)
                {
                    var trimmed = line.Trim();
                    if (trimmed == "[Settings]")
                    {
                        inSettings = true;
                        continue;
                    }
                    if (inSettings && trimmed.StartsWith("icon-theme-name"))
                    {
                        var equalsIndex = trimmed.IndexOf('=');
                        if (equalsIndex >= 0)
                        {
                            var value = trimmed[(equalsIndex + 1)..].Trim();
                            if (!string.IsNullOrEmpty(value))
                                return value;
                        }
                    }
                    if (inSettings && trimmed.StartsWith('[') && trimmed != "[Settings]")
                        inSettings = false;
                }
            }
        }
        catch { }
        return "hicolor";
    }
    private class IconTheme
    {
        public string Name { get; set; } = "";
        public string BasePath { get; set; } = "";
        public List<string> Directories { get; set; } = [];
        public List<string> Inherits { get; set; } = [];
        public Dictionary<string, IconDirectoryInfo> DirectoryInfo { get; set; } = [];
    }
    private class IconDirectoryInfo
    {
        public int Size { get; set; }
        public string Type { get; set; } = "Fixed";
        public int MinSize { get; set; }
        public int MaxSize { get; set; } = int.MaxValue;
        public int Threshold { get; set; } = 2;
        public int Scale { get; set; } = 1;
    }
}

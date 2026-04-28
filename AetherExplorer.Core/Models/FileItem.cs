using CommunityToolkit.Mvvm.ComponentModel;
namespace AetherExplorer.Core.Models;
public sealed partial class FileItem : ObservableObject
{
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _fullPath = string.Empty;
    [ObservableProperty] private string _extension = string.Empty;
    [ObservableProperty] private bool _isDirectory;
    [ObservableProperty] private bool _isHidden;
    [ObservableProperty] private bool _isSymLink;
    [ObservableProperty] private long _size;
    [ObservableProperty] private DateTime _dateCreated;
    [ObservableProperty] private DateTime _dateModified;
    [ObservableProperty] private DateTime _dateAccessed;
    [ObservableProperty] private string _owner = string.Empty;
    [ObservableProperty] private string _permissions = string.Empty;
    [ObservableProperty] private bool _isSelected;
    [ObservableProperty] private bool _isExpanded;
    [ObservableProperty] private bool _isRenaming;
    [ObservableProperty] private object? _thumbnail;
    [ObservableProperty] private string _iconKey = string.Empty;
    [ObservableProperty] private string? _iconPath;
    [ObservableProperty] private CloudSyncState _cloudState = CloudSyncState.None;
    [ObservableProperty] private bool _isVirtualEntry;
    private readonly Lazy<List<FileItem>> _children = new(() => []);
    public IList<FileItem> Children => _children.Value;
    public string SizeDisplay => IsDirectory ? GetDirectoryContentCount() : FormatSize(Size);
    public string TypeDisplay => IsDirectory ? "File folder" : ResolveTypeName(Extension);
    public string DateModifiedDisplay => DateModified.ToString("yyyy-MM-dd HH:mm");
    public string IconGlyph => IsDirectory ? "\uE8B7" : "\uE130";
    private string GetDirectoryContentCount()
    {
        if (!IsDirectory) return string.Empty;
        uint folderCount = (uint)(Size >> 32);
        uint fileCount = (uint)Size;
        if (folderCount == 0 && fileCount == 0) return "0 files, 0 folders";
        return $"{fileCount} file{(fileCount != 1 ? "s" : "")}, {folderCount} folder{(folderCount != 1 ? "s" : "")}";
    }
    public static string FormatSize(long bytes) => bytes switch
    {
        < 1_024 => $"{bytes} B",
        < 1_048_576 => $"{bytes / 1_024.0:F1} KB",
        < 1_073_741_824 => $"{bytes / 1_048_576.0:F1} MB",
        < 1_099_511_627_776L => $"{bytes / 1_073_741_824.0:F2} GB",
        _ => $"{bytes / 1_099_511_627_776.0:F2} TB"
    };
    private static string ResolveTypeName(string ext) => ext.ToLowerInvariant() switch
    {
        ".txt" => "Text Document",
        ".md" => "Markdown File",
        ".pdf" => "PDF Document",
        ".png" or ".jpg" or ".jpeg" or ".webp" or ".gif" or ".bmp" => "Image",
        ".mp4" or ".mkv" or ".avi" or ".mov" => "Video",
        ".mp3" or ".flac" or ".ogg" or ".wav" => "Audio",
        ".zip" or ".tar" or ".gz" or ".bz2" or ".xz" or ".7z" => "Archive",
        ".cs" => "C# Source File",
        ".py" => "Python Script",
        ".js" => "JavaScript File",
        ".ts" => "TypeScript File",
        ".rs" => "Rust Source File",
        ".sh" => "Shell Script",
        ".exe" => "Executable",
        ".deb" => "Debian Package",
        ".rpm" => "RPM Package",
        "" => "File",
        _ => $"{ext.TrimStart('.').ToUpperInvariant()} File"
    };
    public override string ToString() => FullPath;
}
public enum CloudSyncState
{
    None,
    Synced,
    Syncing,
    SyncPending,
    SyncError,
    OnlineOnly
}

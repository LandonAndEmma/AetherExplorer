using CommunityToolkit.Mvvm.ComponentModel;

namespace AetherExplorer.Core.Models;

/// <summary>
/// Represents a file or directory entry in the file system.
/// Implements INotifyPropertyChanged via ObservableObject for live UI binding.
/// </summary>
public sealed partial class FileItem : ObservableObject
{
    // ── Identity ──────────────────────────────────────────────────────────────
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _fullPath = string.Empty;
    [ObservableProperty] private string _extension = string.Empty;
    [ObservableProperty] private bool _isDirectory;
    [ObservableProperty] private bool _isHidden;
    [ObservableProperty] private bool _isSymLink;

    // ── Metadata ──────────────────────────────────────────────────────────────
    [ObservableProperty] private long _size;           // bytes; 0 for directories
    [ObservableProperty] private DateTime _dateCreated;
    [ObservableProperty] private DateTime _dateModified;
    [ObservableProperty] private DateTime _dateAccessed;
    [ObservableProperty] private string _owner = string.Empty;
    [ObservableProperty] private string _permissions = string.Empty; // e.g. "rwxr-xr-x"

    // ── UI State ──────────────────────────────────────────────────────────────
    [ObservableProperty] private bool _isSelected;
    [ObservableProperty] private bool _isExpanded;        // for tree nodes
    [ObservableProperty] private bool _isRenaming;
    [ObservableProperty] private object? _thumbnail;      // Avalonia Bitmap (loaded lazily)
    [ObservableProperty] private string _iconKey = string.Empty; // resolved by IconService

    // ── Cloud / Virtual FS Extras ─────────────────────────────────────────────
    [ObservableProperty] private CloudSyncState _cloudState = CloudSyncState.None;
    [ObservableProperty] private bool _isVirtualEntry;   // e.g. inside .tar.gz

    // ── Children (lazy-loaded for tree view) ──────────────────────────────────
    private readonly Lazy<List<FileItem>> _children = new(() => []);
    public IList<FileItem> Children => _children.Value;

    // ── Computed helpers ───────────────────────────────────────────────────────
    public string SizeDisplay => IsDirectory ? string.Empty : FormatSize(Size);
    public string TypeDisplay => IsDirectory ? "File folder" : ResolveTypeName(Extension);

    // ── Static helpers ─────────────────────────────────────────────────────────
    public static string FormatSize(long bytes) => bytes switch
    {
        < 1_024                    => $"{bytes} B",
        < 1_048_576                => $"{bytes / 1_024.0:F1} KB",
        < 1_073_741_824            => $"{bytes / 1_048_576.0:F1} MB",
        < 1_099_511_627_776L       => $"{bytes / 1_073_741_824.0:F2} GB",
        _                          => $"{bytes / 1_099_511_627_776.0:F2} TB"
    };

    private static string ResolveTypeName(string ext) => ext.ToLowerInvariant() switch
    {
        ".txt"  => "Text Document",
        ".md"   => "Markdown File",
        ".pdf"  => "PDF Document",
        ".png" or ".jpg" or ".jpeg" or ".webp" or ".gif" or ".bmp" => "Image",
        ".mp4" or ".mkv" or ".avi" or ".mov" => "Video",
        ".mp3" or ".flac" or ".ogg" or ".wav" => "Audio",
        ".zip" or ".tar" or ".gz" or ".bz2" or ".xz" or ".7z" => "Archive",
        ".cs"   => "C# Source File",
        ".py"   => "Python Script",
        ".js"   => "JavaScript File",
        ".ts"   => "TypeScript File",
        ".rs"   => "Rust Source File",
        ".sh"   => "Shell Script",
        ".exe"  => "Executable",
        ".deb"  => "Debian Package",
        ".rpm"  => "RPM Package",
        ""      => "File",
        _       => $"{ext.TrimStart('.').ToUpperInvariant()} File"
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

using CommunityToolkit.Mvvm.ComponentModel;

namespace AetherExplorer.Core.Models;

/// <summary>
/// Represents a file or directory entry in the file system.
/// Implements INotifyPropertyChanged via ObservableObject for live UI binding.
/// </summary>
public sealed partial class FileItem : ObservableObject
{
    // ── Identity ──────────────────────────────────────────────────────
    /// <summary>
    /// The name of the file or folder (without path).
    /// </summary>
    [ObservableProperty] private string _name = string.Empty;
    
    /// <summary>
    /// The full path to the file or folder.
    /// </summary>
    [ObservableProperty] private string _fullPath = string.Empty;
    
    /// <summary>
    /// The file extension (including the dot, e.g. ".txt").
    /// </summary>
    [ObservableProperty] private string _extension = string.Empty;
    
    /// <summary>
    /// Whether this item represents a directory.
    /// </summary>
    [ObservableProperty] private bool _isDirectory;
    
    /// <summary>
    /// Whether this item is hidden from normal view.
    /// </summary>
    [ObservableProperty] private bool _isHidden;
    
    /// <summary>
    /// Whether this item is a symbolic link.
    /// </summary>
    [ObservableProperty] private bool _isSymLink;

    // ── Metadata ──────────────────────────────────────────────────────
    /// <summary>
    /// The size of the file in bytes (0 for directories).
    /// </summary>
    [ObservableProperty] private long _size;           // bytes; 0 for directories
    
    /// <summary>
    /// The date and time the file was created.
    /// </summary>
    [ObservableProperty] private DateTime _dateCreated;
    
    /// <summary>
    /// The date and time the file was last modified.
    /// </summary>
    [ObservableProperty] private DateTime _dateModified;
    
    /// <summary>
    /// The date and time the file was last accessed.
    /// </summary>
    [ObservableProperty] private DateTime _dateAccessed;
    
    /// <summary>
    /// The owner of the file (Unix systems only).
    /// </summary>
    [ObservableProperty] private string _owner = string.Empty;
    
    /// <summary>
    /// The file permissions (e.g. "rwxr-xr-x").
    /// </summary>
    [ObservableProperty] private string _permissions = string.Empty; // e.g. "rwxr-xr-x"

    // ── UI State ──────────────────────────────────────────────────────
    /// <summary>
    /// Whether this item is currently selected in the UI.
    /// </summary>
    [ObservableProperty] private bool _isSelected;
    
    /// <summary>
    /// Whether this item is expanded in tree view.
    /// </summary>
    [ObservableProperty] private bool _isExpanded;        // for tree nodes
    
    /// <summary>
    /// Whether this item is currently being renamed.
    /// </summary>
    [ObservableProperty] private bool _isRenaming;
    
    /// <summary>
    /// The thumbnail image for this item (Avalonia Bitmap, loaded lazily).
    /// </summary>
    [ObservableProperty] private object? _thumbnail;      // Avalonia Bitmap (loaded lazily)
    
    /// <summary>
    /// The icon key for this item (resolved by IconService).
    /// </summary>
    [ObservableProperty] private string _iconKey = string.Empty; // resolved by IconService

    // ── Cloud / Virtual FS Extras ─────────────────────────────────────
    /// <summary>
    /// The cloud synchronization state of this item.
    /// </summary>
    [ObservableProperty] private CloudSyncState _cloudState = CloudSyncState.None;
    
    /// <summary>
    /// Whether this item is a virtual entry (e.g., inside an archive).
    /// </summary>
    [ObservableProperty] private bool _isVirtualEntry;   // e.g. inside .tar.gz

    // ── Children (lazy-loaded for tree view) ──────────────────────────
    /// <summary>
    /// Child items (lazy-loaded for tree view performance).
    /// </summary>
    private readonly Lazy<List<FileItem>> _children = new(() => []);
    /// <summary>
    /// Gets the child items of this directory.
    /// </summary>
    /// <returns>A list of child file items.</returns>
    public IList<FileItem> Children => _children.Value;

    // ── Computed helpers ───────────────────────────────────────────────
    /// <summary>
    /// Gets the formatted size display for this item.
    /// </summary>
    /// <returns>Formatted size string (e.g., "1.2 MB").</returns>
    public string SizeDisplay => IsDirectory ? GetDirectoryContentCount() : FormatSize(Size);
    
    /// <summary>
    /// Gets the type display for this item.
    /// </summary>
    /// <returns>Human-readable type description.</returns>
    public string TypeDisplay => IsDirectory ? "File folder" : ResolveTypeName(Extension);
    
    /// <summary>
    /// Gets the formatted date modified display.
    /// </summary>
    /// <returns>Date in "yyyy-MM-dd HH:mm" format.</returns>
    public string DateModifiedDisplay => DateModified.ToString("yyyy-MM-dd HH:mm");
    
    /// <summary>
    /// Gets the appropriate icon glyph for this item.
    /// </summary>
    /// <returns>Unicode character for folder or file icon.</returns>
    public string IconGlyph => IsDirectory ? "\uE8B7" : "\uE130";

    /// <summary>
    /// Gets a content count summary for directories.
    /// </summary>
    /// <returns>Formatted string showing file and folder counts.</returns>
    private string GetDirectoryContentCount()
    {
        if (!IsDirectory) return string.Empty;

        // Extract counts from Size field: high 32 bits = folders, low 32 bits = files
        uint folderCount = (uint)(Size >> 32);
        uint fileCount = (uint)Size;

        if (folderCount == 0 && fileCount == 0)
            return "0 files, 0 folders";

        return $"{fileCount} file{(fileCount != 1 ? "s" : "")}, {folderCount} folder{(folderCount != 1 ? "s" : "")}";
    }

    // ── Static helpers ─────────────────────────────────────────────────
    /// <summary>
    /// Formats a byte size into human-readable string.
    /// </summary>
    /// <param name="bytes">The size in bytes.</param>
    /// <returns>Formatted size string (e.g., "1.2 MB").</returns>
    public static string FormatSize(long bytes) => bytes switch
    {
        < 1_024 => $"{bytes} B",
        < 1_048_576 => $"{bytes / 1_024.0:F1} KB",
        < 1_073_741_824 => $"{bytes / 1_048_576.0:F1} MB",
        < 1_099_511_627_776L => $"{bytes / 1_073_741_824.0:F2} GB",
        _ => $"{bytes / 1_099_511_627_776.0:F2} TB"
    };

    /// <summary>
    /// Resolves a file extension to a human-readable type name.
    /// </summary>
    /// <param name="ext">The file extension (including dot).</param>
    /// <returns>Human-readable type description.</returns>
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

    /// <summary>
    /// Returns the full path as the string representation.
    /// </summary>
    /// <returns>The full path of this file item.</returns>
    public override string ToString() => FullPath;
}

/// <summary>
/// Represents the cloud synchronization state of a file or folder.
/// </summary>
public enum CloudSyncState
{
    /// <summary>No cloud synchronization.</summary>
    None,
    /// <summary>Successfully synced with cloud.</summary>
    Synced,
    /// <summary>Currently syncing with cloud.</summary>
    Syncing,
    /// <summary>Sync is pending.</summary>
    SyncPending,
    /// <summary>Sync encountered an error.</summary>
    SyncError,
    /// <summary>Only available online (not synced).</summary>
    OnlineOnly
}

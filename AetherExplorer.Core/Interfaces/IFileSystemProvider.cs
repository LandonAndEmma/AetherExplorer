using AetherExplorer.Core.Models;

namespace AetherExplorer.Core.Interfaces;

/// <summary>
/// Primary abstraction for all file system operations.
/// Implementations: LocalFileSystemProvider (real disk), MockFileSystemProvider (tests).
/// </summary>
public interface IFileSystemProvider
{
    // ── Enumeration ────────────────────────────────────────────────────────────
    IAsyncEnumerable<FileItem> EnumerateAsync(
        string path,
        bool showHidden = false,
        CancellationToken ct = default);

    Task<FileItem?> GetItemAsync(string path, CancellationToken ct = default);

    // ── CRUD ───────────────────────────────────────────────────────────────────
    Task<FileItem> CreateFolderAsync(string parentPath, string name, CancellationToken ct = default);
    Task<FileItem> CreateFileAsync(string parentPath, string name, CancellationToken ct = default);
    Task DeleteAsync(IEnumerable<string> paths, bool permanent = false, CancellationToken ct = default);
    Task RenameAsync(string path, string newName, CancellationToken ct = default);
    Task<FileOperation> CopyAsync(IEnumerable<string> sources, string destination,
        FileOperationOptions? options = null,
        IProgress<FileOperation>? progress = null,
        CancellationToken ct = default);
    Task<FileOperation> MoveAsync(IEnumerable<string> sources, string destination,
        FileOperationOptions? options = null,
        IProgress<FileOperation>? progress = null,
        CancellationToken ct = default);

    // ── Info ───────────────────────────────────────────────────────────────────
    Task<long> GetFolderSizeAsync(string path, CancellationToken ct = default);
    Task<DriveInfo[]> GetDrivesAsync(CancellationToken ct = default);
    IObservable<FileSystemChange> WatchDirectory(string path);

    // ── Permissions ────────────────────────────────────────────────────────────
    bool CanRead(string path);
    bool CanWrite(string path);
    Task<bool> ElevateAsync(string path, CancellationToken ct = default);

    // ── Archive ────────────────────────────────────────────────────────────────
    IAsyncEnumerable<FileItem> BrowseArchiveAsync(string archivePath, CancellationToken ct = default);
    Task ExtractArchiveAsync(string archivePath, string destination,
        FileOperationOptions? options = null,
        IProgress<FileOperation>? progress = null,
        CancellationToken ct = default);
}

public record FileSystemChange(FileSystemChangeKind Kind, string Path, string? OldPath = null);

public enum FileSystemChangeKind { Created, Deleted, Renamed, Modified }

public enum FileConflictPolicy
{
    Ask,
    Overwrite,
    Skip
}

public sealed record FileOperationOptions(
    FileConflictPolicy ConflictPolicy = FileConflictPolicy.Ask,
    int RetryCount = 1,
    TimeSpan? RetryDelay = null
);

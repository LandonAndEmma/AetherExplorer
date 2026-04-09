using AetherExplorer.Core.Models;

namespace AetherExplorer.Core.Interfaces;

/// <summary>
/// Primary abstraction for all file system operations.
/// Implementations: LocalFileSystemProvider (real disk), MockFileSystemProvider (tests).
/// </summary>
public interface IFileSystemProvider
{
    // ── Enumeration ────────────────────────────────────────────────────────────
    /// <summary>
    /// Enumerates files and folders in the specified directory.
    /// </summary>
    /// <param name="path">The directory path to enumerate.</param>
    /// <param name="showHidden">Whether to include hidden files and folders.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>An async enumerable of file items.</returns>
    IAsyncEnumerable<FileItem> EnumerateAsync(
        string path,
        bool showHidden = false,
        CancellationToken ct = default);

    /// <summary>
    /// Gets information about a specific file or folder.
    /// </summary>
    /// <param name="path">The path to the file or folder.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A file item if found, null otherwise.</returns>
    Task<FileItem?> GetItemAsync(string path, CancellationToken ct = default);

    // ── CRUD ───────────────────────────────────────────────────────────────────
    /// <summary>
    /// Creates a new folder in the specified parent directory.
    /// </summary>
    /// <param name="parentPath">The parent directory path.</param>
    /// <param name="name">The name of the folder to create.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created folder item.</returns>
    Task<FileItem> CreateFolderAsync(string parentPath, string name, CancellationToken ct = default);

    /// <summary>
    /// Creates a new file in the specified parent directory.
    /// </summary>
    /// <param name="parentPath">The parent directory path.</param>
    /// <param name="name">The name of the file to create.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created file item.</returns>
    Task<FileItem> CreateFileAsync(string parentPath, string name, CancellationToken ct = default);

    /// <summary>
    /// Deletes the specified files and folders.
    /// </summary>
    /// <param name="paths">The paths to delete.</param>
    /// <param name="permanent">Whether to permanently delete (bypass recycle bin).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task representing the delete operation.</returns>
    Task DeleteAsync(IEnumerable<string> paths, bool permanent = false, CancellationToken ct = default);

    /// <summary>
    /// Renames a file or folder.
    /// </summary>
    /// <param name="path">The current path of the file or folder.</param>
    /// <param name="newName">The new name for the file or folder.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task representing the rename operation.</returns>
    Task RenameAsync(string path, string newName, CancellationToken ct = default);
    /// <summary>
    /// Copies files and folders to the specified destination.
    /// </summary>
    /// <param name="sources">The source paths to copy.</param>
    /// <param name="destination">The destination directory.</param>
    /// <param name="options">Options for the copy operation.</param>
    /// <param name="progress">Progress reporter for the operation.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A file operation representing the copy task.</returns>
    Task<FileOperation> CopyAsync(IEnumerable<string> sources, string destination,
        FileOperationOptions? options = null,
        IProgress<FileOperation>? progress = null,
        CancellationToken ct = default);

    /// <summary>
    /// Moves files and folders to the specified destination.
    /// </summary>
    /// <param name="sources">The source paths to move.</param>
    /// <param name="destination">The destination directory.</param>
    /// <param name="options">Options for the move operation.</param>
    /// <param name="progress">Progress reporter for the operation.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A file operation representing the move task.</returns>
    Task<FileOperation> MoveAsync(IEnumerable<string> sources, string destination,
        FileOperationOptions? options = null,
        IProgress<FileOperation>? progress = null,
        CancellationToken ct = default);

    // ── Info ───────────────────────────────────────────────────────────────────
    /// <summary>
    /// Calculates the total size of a folder and its contents.
    /// </summary>
    /// <param name="path">The folder path to calculate size for.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The total size in bytes.</returns>
    Task<long> GetFolderSizeAsync(string path, CancellationToken ct = default);

    /// <summary>
    /// Gets information about available drives.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>An array of drive information.</returns>
    Task<DriveInfo[]> GetDrivesAsync(CancellationToken ct = default);

    /// <summary>
    /// Watches a directory for file system changes.
    /// </summary>
    /// <param name="path">The directory path to watch.</param>
    /// <returns>An observable of file system changes.</returns>
    IObservable<FileSystemChange> WatchDirectory(string path);

    // ── Permissions ────────────────────────────────────────────────────────────
    /// <summary>
    /// Checks if the current user has read permissions for the specified path.
    /// </summary>
    /// <param name="path">The path to check.</param>
    /// <returns>True if read access is allowed, false otherwise.</returns>
    bool CanRead(string path);

    /// <summary>
    /// Checks if the current user has write permissions for the specified path.
    /// </summary>
    /// <param name="path">The path to check.</param>
    /// <returns>True if write access is allowed, false otherwise.</returns>
    bool CanWrite(string path);

    /// <summary>
    /// Attempts to elevate permissions for the specified path.
    /// </summary>
    /// <param name="path">The path requiring elevated access.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True if elevation was successful, false otherwise.</returns>
    Task<bool> ElevateAsync(string path, CancellationToken ct = default);

    // ── Archive ────────────────────────────────────────────────────────────────
    /// <summary>
    /// Browses the contents of an archive file.
    /// </summary>
    /// <param name="archivePath">The path to the archive file.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>An async enumerable of archive contents.</returns>
    IAsyncEnumerable<FileItem> BrowseArchiveAsync(string archivePath, CancellationToken ct = default);

    /// <summary>
    /// Extracts an archive to the specified destination.
    /// </summary>
    /// <param name="archivePath">The path to the archive file.</param>
    /// <param name="destination">The destination directory.</param>
    /// <param name="options">Options for the extraction operation.</param>
    /// <param name="progress">Progress reporter for the operation.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A file operation representing the extraction task.</returns>
    Task ExtractArchiveAsync(string archivePath, string destination,
        FileOperationOptions? options = null,
        IProgress<FileOperation>? progress = null,
        CancellationToken ct = default);
}

/// <summary>
/// Represents a file system change event.
/// </summary>
/// <param name="Kind">The type of change that occurred.</param>
/// <param name="Path">The current path of the affected item.</param>
/// <param name="OldPath">The previous path (for rename operations).</param>
public record FileSystemChange(FileSystemChangeKind Kind, string Path, string? OldPath = null);

/// <summary>
/// Types of file system changes that can be observed.
/// </summary>
public enum FileSystemChangeKind 
{ 
    /// <summary>A file or folder was created.</summary>
    Created, 
    /// <summary>A file or folder was deleted.</summary>
    Deleted, 
    /// <summary>A file or folder was renamed.</summary>
    Renamed, 
    /// <summary>A file or folder was modified.</summary>
    Modified 
}

/// <summary>
/// Policy for handling file conflicts during copy/move operations.
/// </summary>
public enum FileConflictPolicy
{
    /// <summary>Prompt the user to resolve the conflict.</summary>
    Ask,
    /// <summary>Automatically overwrite existing files.</summary>
    Overwrite,
    /// <summary>Skip files that would cause conflicts.</summary>
    Skip
}

/// <summary>
/// Options for file operations such as copy and move.
/// </summary>
/// <param name="ConflictPolicy">How to handle file conflicts.</param>
/// <param name="RetryCount">Number of times to retry failed operations.</param>
/// <param name="RetryDelay">Delay between retry attempts.</param>
public sealed record FileOperationOptions(
    FileConflictPolicy ConflictPolicy = FileConflictPolicy.Ask,
    int RetryCount = 1,
    TimeSpan? RetryDelay = null
);

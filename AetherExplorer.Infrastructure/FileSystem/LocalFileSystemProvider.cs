using System.Collections.Concurrent;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using AetherExplorer.Core.Interfaces;
using AetherExplorer.Core.Models;
using Microsoft.Extensions.Logging;

namespace AetherExplorer.Infrastructure.FileSystem;

/// <summary>
/// Production implementation of IFileSystemProvider for the local disk.
/// Uses async/IAsyncEnumerable throughout to keep the UI thread free.
/// </summary>
public sealed class LocalFileSystemProvider : IFileSystemProvider, IDisposable
{
    private readonly ILogger<LocalFileSystemProvider> _log;
    private readonly Dictionary<string, FileSystemWatcher> _watchers = [];
    private readonly Dictionary<string, Subject<FileSystemChange>> _subjects = [];
    private readonly ConcurrentDictionary<string, DateTimeOffset> _recentEvents = new();

    public LocalFileSystemProvider(ILogger<LocalFileSystemProvider> log) => _log = log;

    // ── Enumerate ──────────────────────────────────────────────────────────────
    public async IAsyncEnumerable<FileItem> EnumerateAsync(
        string path,
        bool showHidden = false,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        if (!Directory.Exists(path))
        {
            _log.LogWarning("Directory not found: {Path}", path);
            yield break;
        }

        // Enumerate on a background thread, yield items as they arrive
        var options = new EnumerationOptions
        {
            IgnoreInaccessible = true,
            ReturnSpecialDirectories = false,
            AttributesToSkip = showHidden
                ? FileAttributes.System
                : FileAttributes.Hidden | FileAttributes.System
        };

        foreach (var entry in Directory.EnumerateFileSystemEntries(path, "*", options))
        {
            ct.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return BuildFileItem(entry);
        }
    }

    private static FileItem BuildFileItem(string path)
    {
        var isDir = Directory.Exists(path);
        var info = isDir
            ? (FileSystemInfo)new DirectoryInfo(path)
            : new FileInfo(path);

        var fileItem = new FileItem
        {
            Name = info.Name,
            FullPath = info.FullName,
            Extension = isDir ? string.Empty : Path.GetExtension(path).ToLowerInvariant(),
            IsDirectory = isDir,
            IsHidden = info.Attributes.HasFlag(FileAttributes.Hidden),
            IsSymLink = info.Attributes.HasFlag(FileAttributes.ReparsePoint),
            Size = isDir ? 0 : ((FileInfo)info).Length,
            DateCreated = info.CreationTime,
            DateModified = info.LastWriteTime,
            DateAccessed = info.LastAccessTime,
            Permissions = RuntimeInformation.IsOSPlatform(OSPlatform.Linux)
                ? GetUnixPermissions(path)
                : string.Empty,
            IconKey = ResolveIconKey(path, isDir),
        };

        // Calculate directory content count for directories
        if (isDir)
        {
            try
            {
                var dirInfo = (DirectoryInfo)info;
                var subdirs = dirInfo.GetDirectories().Length;
                var files = dirInfo.GetFiles().Length;
                fileItem.Size = ((long)(uint)subdirs << 32) | (uint)files; // Store counts in Size field: high 32 bits = folders, low 32 bits = files
            }
            catch
            {
                // If we can't access the directory, keep Size as 0
            }
        }

        return fileItem;
    }

    // ── Get Single Item ────────────────────────────────────────────────────────
    public Task<FileItem?> GetItemAsync(string path, CancellationToken ct = default)
    {
        if (!File.Exists(path) && !Directory.Exists(path))
            return Task.FromResult<FileItem?>(null);
        return Task.FromResult<FileItem?>(BuildFileItem(path));
    }

    // ── CRUD ───────────────────────────────────────────────────────────────────
    public async Task<FileItem> CreateFolderAsync(string parentPath, string name, CancellationToken ct = default)
    {
        var target = Path.Combine(parentPath, name);
        await Task.Run(() => Directory.CreateDirectory(target), ct);
        return BuildFileItem(target);
    }

    public async Task<FileItem> CreateFileAsync(string parentPath, string name, CancellationToken ct = default)
    {
        var target = Path.Combine(parentPath, name);
        await Task.Run(() => File.Create(target).Dispose(), ct);
        return BuildFileItem(target);
    }

    public async Task DeleteAsync(IEnumerable<string> paths, bool permanent = false, CancellationToken ct = default)
    {
        foreach (var p in paths)
        {
            ct.ThrowIfCancellationRequested();
            if (!permanent && RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                await MoveToTrashAsync(p, ct);
                continue;
            }

            await Task.Run(() =>
            {
                if (Directory.Exists(p))
                    Directory.Delete(p, recursive: true);
                else if (File.Exists(p))
                    File.Delete(p);
            }, ct);
        }
    }

    public async Task RenameAsync(string path, string newName, CancellationToken ct = default)
    {
        var parent = Path.GetDirectoryName(path)!;
        var target = Path.Combine(parent, newName);
        await Task.Run(() =>
        {
            if (Directory.Exists(path)) Directory.Move(path, target);
            else File.Move(path, target);
        }, ct);
    }

    public async Task<FileOperation> CopyAsync(
        IEnumerable<string> sources,
        string destination,
        FileOperationOptions? options = null,
        IProgress<FileOperation>? progress = null,
        CancellationToken ct = default)
    {
        options ??= new FileOperationOptions();
        var op = new FileOperation
        {
            Type = OperationType.Copy,
            DestinationPath = destination,
            Status = OperationStatus.Running
        };
        var sourceList = sources.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList();
        op.TotalFiles = sourceList.Count;

        foreach (var src in sourceList)
        {
            ct.ThrowIfCancellationRequested();
            op.CurrentFile = src;
            op.SourcePath = src;
            var dest = Path.Combine(destination, Path.GetFileName(src));
            await ExecuteWithRetryAsync(async () =>
            {
                if (Directory.Exists(src))
                    await CopyDirectoryAsync(src, dest, op, options, progress, ct);
                else
                    await CopyFileWithProgressAsync(src, ResolveDestination(dest, options.ConflictPolicy), op, progress, ct);
            }, options, ct);
            op.FilesProcessed++;
            progress?.Report(op);
        }
        op.Status = OperationStatus.Completed;
        op.ProgressPercent = 100;
        op.FinishedAt = DateTimeOffset.UtcNow;
        progress?.Report(op);
        return op;
    }

    public async Task<FileOperation> MoveAsync(
        IEnumerable<string> sources,
        string destination,
        FileOperationOptions? options = null,
        IProgress<FileOperation>? progress = null,
        CancellationToken ct = default)
    {
        // Copy then delete — handles cross-device moves correctly
        var op = await CopyAsync(sources, destination, options, progress, ct);
        if (op.Status == OperationStatus.Completed)
            await DeleteAsync(sources, permanent: true, ct);
        return op;
    }

    // ── Folder Size ────────────────────────────────────────────────────────────
    public Task<long> GetFolderSizeAsync(string path, CancellationToken ct = default) =>
        Task.Run(() =>
            Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories)
                .Sum(f => new FileInfo(f).Length), ct);

    // ── Drives ────────────────────────────────────────────────────────────────
    public Task<DriveInfo[]> GetDrivesAsync(CancellationToken ct = default) =>
        Task.Run(() => DriveInfo.GetDrives()
            .Where(d => d.IsReady && IsPhysicalDrive(d) && ShouldShowDrive(d))
            .ToArray(), ct);

    private static bool IsPhysicalDrive(DriveInfo drive)
    {
        return drive.DriveType switch
        {
            DriveType.Fixed => true,      // Internal hard drives/SSDs
            DriveType.Removable => true,  // USB drives, external drives
            _ => false                    // Network, CD-ROM, etc.
        };
    }

    private static bool ShouldShowDrive(DriveInfo drive)
    {
        var isWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

        if (isWindows)
        {
            // On Windows, show all physical drives
            return true;
        }
        else
        {
            // On Linux/Unix, show the root drive ("/") and removable media
            var fullPath = drive.RootDirectory.FullName;

            // Handle root directory specially - don't trim it
            var rootPath = fullPath == "/" ? "/" : fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            // Show root drive
            if (rootPath == "/")
                return true;

            // Show removable media (USB drives, SD cards, etc.) that are mounted in /media or /mnt
            if (drive.DriveType == DriveType.Removable &&
                (rootPath.StartsWith("/media/") || rootPath.StartsWith("/mnt/")))
                return true;

            return false;
        }
    }

    // ── File Watcher ──────────────────────────────────────────────────────────
    public IObservable<FileSystemChange> WatchDirectory(string path)
    {
        if (_subjects.TryGetValue(path, out var existing))
            return existing;

        var subject = new Subject<FileSystemChange>();
        var watcher = new FileSystemWatcher(path)
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite,
            IncludeSubdirectories = false,
            EnableRaisingEvents = true
        };
        watcher.Created += (_, e) => subject.OnNext(new(FileSystemChangeKind.Created, e.FullPath));
        watcher.Deleted += (_, e) => subject.OnNext(new(FileSystemChangeKind.Deleted, e.FullPath));
        watcher.Renamed += (_, e) => subject.OnNext(new(FileSystemChangeKind.Renamed, e.FullPath, e.OldFullPath));
        watcher.Changed += (_, e) => subject.OnNext(new(FileSystemChangeKind.Modified, e.FullPath));
        watcher.Error += (_, e) => subject.OnError(e.GetException());

        _watchers[path] = watcher;
        _subjects[path] = subject;
        return subject.Where(c => ShouldEmit(c.Path));
    }

    // ── Permissions ────────────────────────────────────────────────────────────
    public bool CanRead(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                var probe = Directory.EnumerateFileSystemEntries(path).Take(1).ToList();
                return true;
            }
            using var _ = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return true;
        }
        catch { return false; }
    }

    public bool CanWrite(string path)
    {
        try
        {
            var parent = Directory.Exists(path) ? path : Path.GetDirectoryName(path)!;
            var tmp = Path.Combine(parent, $".aether_write_check_{Guid.NewGuid()}");
            File.Create(tmp).Dispose();
            File.Delete(tmp);
            return true;
        }
        catch { return false; }
    }

    public async Task<bool> ElevateAsync(string path, CancellationToken ct = default)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            return false;
        // Launch pkexec or sudo for privilege escalation on Linux
        var proc = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = "pkexec",
            Arguments = $"chmod o+rw \"{path}\"",
            UseShellExecute = false
        });
        if (proc is null) return false;
        await proc.WaitForExitAsync(ct);
        return proc.ExitCode == 0;
    }

    // ── Archive browsing ───────────────────────────────────────────────────────
    public async IAsyncEnumerable<FileItem> BrowseArchiveAsync(
        string archivePath,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        using var fs = File.OpenRead(archivePath);
        using var input = new ICSharpCode.SharpZipLib.Zip.ZipInputStream(fs);
        ICSharpCode.SharpZipLib.Zip.ZipEntry? entry;
        while ((entry = input.GetNextEntry()) is not null)
        {
            ct.ThrowIfCancellationRequested();
            yield return new FileItem
            {
                Name = Path.GetFileName(entry.Name.TrimEnd('/')),
                FullPath = $"{archivePath}:/{entry.Name}",
                IsDirectory = entry.IsDirectory,
                Extension = Path.GetExtension(entry.Name).ToLowerInvariant(),
                Size = entry.Size,
                DateModified = entry.DateTime,
                IsVirtualEntry = true,
                IconKey = ResolveIconKey(entry.Name, entry.IsDirectory)
            };
        }
        await Task.CompletedTask;
    }

    public async Task ExtractArchiveAsync(string archivePath, string destination,
        FileOperationOptions? options = null, IProgress<FileOperation>? progress = null, CancellationToken ct = default)
    {
        var op = new FileOperation
        {
            Type = OperationType.Extract,
            SourcePath = archivePath,
            DestinationPath = destination,
            Status = OperationStatus.Running
        };
        progress?.Report(op);

        await Task.Run(() =>
        {
            var fastZip = new ICSharpCode.SharpZipLib.Zip.FastZip();
            fastZip.ExtractZip(archivePath, destination, string.Empty);
            op.Status = OperationStatus.Completed;
            op.ProgressPercent = 100;
            progress?.Report(op);
        }, ct);
    }

    // ── Private helpers ────────────────────────────────────────────────────────
    private static async Task CopyFileWithProgressAsync(
        string source, string destination, FileOperation op,
        IProgress<FileOperation>? progress, CancellationToken ct)
    {
        const int BufferSize = 81_920; // 80 KB
        var sourceInfo = new FileInfo(source);
        op.TotalBytes += sourceInfo.Length;

        await using var srcStream = new FileStream(source, FileMode.Open, FileAccess.Read,
            FileShare.Read, BufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await using var destStream = new FileStream(destination, FileMode.Create, FileAccess.Write,
            FileShare.None, BufferSize, FileOptions.Asynchronous | FileOptions.WriteThrough);

        var buffer = new byte[BufferSize];
        int read;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        long lastBytes = 0;

        while ((read = await srcStream.ReadAsync(buffer, ct)) > 0)
        {
            await destStream.WriteAsync(buffer.AsMemory(0, read), ct);
            op.BytesTransferred += read;
            op.ProgressPercent = op.TotalBytes > 0
                ? (double)op.BytesTransferred / op.TotalBytes * 100 : 0;

            if (sw.ElapsedMilliseconds >= 500)
            {
                op.TransferSpeedBytesPerSec = (op.BytesTransferred - lastBytes)
                    / (sw.Elapsed.TotalSeconds);
                lastBytes = op.BytesTransferred;
                sw.Restart();
                progress?.Report(op);
            }
        }
        progress?.Report(op);
    }

    private async Task CopyDirectoryAsync(string src, string dest, FileOperation op,
        FileOperationOptions options, IProgress<FileOperation>? progress, CancellationToken ct)
    {
        Directory.CreateDirectory(dest);
        foreach (var file in Directory.EnumerateFiles(src))
            await CopyFileWithProgressAsync(file, Path.Combine(dest, Path.GetFileName(file)),
                op, progress, ct);
        foreach (var dir in Directory.EnumerateDirectories(src))
            await CopyDirectoryAsync(dir, Path.Combine(dest, Path.GetFileName(dir)),
                op, options, progress, ct);
    }

    private static string GetUnixPermissions(string path)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            return string.Empty;
        try
        {
            var mode = File.GetUnixFileMode(path);
            return mode.ToString();
        }
        catch
        {
            return string.Empty;
        }
    }

    private static string ResolveIconKey(string path, bool isDir)
    {
        if (isDir) return "folder";
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".webp" or ".svg" => "image-file",
            ".mp4" or ".mkv" or ".avi" or ".mov" or ".wmv" => "video-file",
            ".mp3" or ".flac" or ".ogg" or ".wav" or ".aac" => "audio-file",
            ".pdf" => "pdf-file",
            ".zip" or ".tar" or ".gz" or ".bz2" or ".xz" or ".7z" or ".rar" => "archive-file",
            ".cs" => "csharp-file",
            ".py" => "python-file",
            ".js" or ".ts" => "script-file",
            ".sh" => "shell-file",
            ".txt" or ".md" or ".log" => "text-file",
            ".exe" or ".deb" or ".rpm" or ".appimage" => "executable-file",
            _ => "generic-file"
        };
    }

    private static string ResolveDestination(string destination, FileConflictPolicy policy)
    {
        if (!File.Exists(destination) && !Directory.Exists(destination))
            return destination;
        if (policy == FileConflictPolicy.Skip)
            throw new IOException("Conflict policy skipped existing target.");
        if (policy == FileConflictPolicy.Overwrite)
        {
            if (File.Exists(destination)) File.Delete(destination);
            else if (Directory.Exists(destination)) Directory.Delete(destination, true);
            return destination;
        }

        var directory = Path.GetDirectoryName(destination) ?? ".";
        var name = Path.GetFileNameWithoutExtension(destination);
        var ext = Path.GetExtension(destination);
        var i = 1;
        string candidate;
        do
        {
            candidate = Path.Combine(directory, $"{name} ({i++}){ext}");
        } while (File.Exists(candidate) || Directory.Exists(candidate));
        return candidate;
    }

    private async Task MoveToTrashAsync(string path, CancellationToken ct)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var trash = Path.Combine(home, ".local", "share", "Trash", "files");
        Directory.CreateDirectory(trash);
        var target = ResolveDestination(Path.Combine(trash, Path.GetFileName(path)), FileConflictPolicy.Ask);
        await Task.Run(() =>
        {
            if (Directory.Exists(path)) Directory.Move(path, target);
            else if (File.Exists(path)) File.Move(path, target);
        }, ct);
    }

    private static async Task ExecuteWithRetryAsync(Func<Task> work, FileOperationOptions options, CancellationToken ct)
    {
        var retries = Math.Max(0, options.RetryCount);
        var delay = options.RetryDelay ?? TimeSpan.FromMilliseconds(200);
        for (var attempt = 0; ; attempt++)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await work();
                return;
            }
            catch when (attempt < retries)
            {
                await Task.Delay(delay, ct);
            }
        }
    }

    private bool ShouldEmit(string path)
    {
        var now = DateTimeOffset.UtcNow;
        if (_recentEvents.TryGetValue(path, out var previous) &&
            now - previous < TimeSpan.FromMilliseconds(100))
            return false;
        _recentEvents[path] = now;
        return true;
    }

    public void Dispose()
    {
        foreach (var w in _watchers.Values) w.Dispose();
        foreach (var s in _subjects.Values) s.OnCompleted();
    }
}

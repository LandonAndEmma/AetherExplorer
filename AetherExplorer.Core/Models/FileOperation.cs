using CommunityToolkit.Mvvm.ComponentModel;

namespace AetherExplorer.Core.Models;

/// <summary>
/// Types of file operations that can be performed.
/// </summary>
public enum OperationType 
{ 
    /// <summary>Copy files or folders.</summary>
    Copy, 
    /// <summary>Move files or folders.</summary>
    Move, 
    /// <summary>Delete files or folders.</summary>
    Delete, 
    /// <summary>Rename a file or folder.</summary>
    Rename, 
    /// <summary>Extract archive contents.</summary>
    Extract, 
    /// <summary>Compress files into archive.</summary>
    Compress 
}
/// <summary>
/// Status of an ongoing file operation.
/// </summary>
public enum OperationStatus 
{ 
    /// <summary>Operation is waiting to start.</summary>
    Queued, 
    /// <summary>Operation is currently running.</summary>
    Running, 
    /// <summary>Operation is paused.</summary>
    Paused, 
    /// <summary>Operation completed successfully.</summary>
    Completed, 
    /// <summary>Operation failed.</summary>
    Failed, 
    /// <summary>Operation was cancelled.</summary>
    Cancelled 
}

/// <summary>
/// Tracks progress and state of an async file operation.
/// </summary>
public sealed partial class FileOperation : ObservableObject
{
    /// <summary>
    /// Unique identifier for this operation.
    /// </summary>
    public Guid Id { get; } = Guid.NewGuid();

    /// <summary>
    /// The type of operation being performed.
    /// </summary>
    [ObservableProperty] private OperationType _type;
    
    /// <summary>
    /// The current status of the operation.
    /// </summary>
    [ObservableProperty] private OperationStatus _status = OperationStatus.Queued;
    
    /// <summary>
    /// The source path for the operation.
    /// </summary>
    [ObservableProperty] private string _sourcePath = string.Empty;
    
    /// <summary>
    /// The destination path for the operation.
    /// </summary>
    [ObservableProperty] private string _destinationPath = string.Empty;
    
    /// <summary>
    /// The progress percentage (0.0 to 100.0).
    /// </summary>
    [ObservableProperty] private double _progressPercent;
    
    /// <summary>
    /// Number of bytes transferred so far.
    /// </summary>
    [ObservableProperty] private long _bytesTransferred;
    
    /// <summary>
    /// Total bytes to transfer.
    /// </summary>
    [ObservableProperty] private long _totalBytes;
    
    /// <summary>
    /// The currently processing file name.
    /// </summary>
    [ObservableProperty] private string _currentFile = string.Empty;
    
    /// <summary>
    /// Error message if operation failed.
    /// </summary>
    [ObservableProperty] private string? _errorMessage;
    
    /// <summary>
    /// Current transfer speed in bytes per second.
    /// </summary>
    [ObservableProperty] private double _transferSpeedBytesPerSec;
    
    /// <summary>
    /// Number of files processed so far.
    /// </summary>
    [ObservableProperty] private int _filesProcessed;
    
    /// <summary>
    /// Total number of files to process.
    /// </summary>
    [ObservableProperty] private int _totalFiles;
    
    /// <summary>
    /// When the operation started.
    /// </summary>
    [ObservableProperty] private DateTimeOffset _startedAt = DateTimeOffset.UtcNow;
    
    /// <summary>
    /// When the operation finished (null if still running).</summary>
    [ObservableProperty] private DateTimeOffset? _finishedAt;

    /// <summary>
    /// Gets the formatted transfer speed display.
    /// </summary>
    /// <returns>Formatted speed string (e.g., "1.2 MB/s").</returns>
    public string SpeedDisplay => FileItem.FormatSize((long)TransferSpeedBytesPerSec) + "/s";

    /// <summary>
    /// Cancellation token source for this operation.
    /// </summary>
    public CancellationTokenSource CancellationSource { get; } = new();
    
    /// <summary>
    /// Cancellation token for this operation.
    /// </summary>
    public CancellationToken CancellationToken => CancellationSource.Token;

    /// <summary>
    /// Gets the duration of the operation.
    /// </summary>
    /// <returns>TimeSpan from start to finish.</returns>
    public TimeSpan Duration => (FinishedAt ?? DateTimeOffset.UtcNow) - StartedAt;
}

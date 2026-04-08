using CommunityToolkit.Mvvm.ComponentModel;

namespace AetherExplorer.Core.Models;

public enum OperationType { Copy, Move, Delete, Rename, Extract, Compress }
public enum OperationStatus { Queued, Running, Paused, Completed, Failed, Cancelled }

/// <summary>Tracks progress and state of an async file operation.</summary>
public sealed partial class FileOperation : ObservableObject
{
    public Guid Id { get; } = Guid.NewGuid();

    [ObservableProperty] private OperationType _type;
    [ObservableProperty] private OperationStatus _status = OperationStatus.Queued;
    [ObservableProperty] private string _sourcePath = string.Empty;
    [ObservableProperty] private string _destinationPath = string.Empty;
    [ObservableProperty] private double _progressPercent;
    [ObservableProperty] private long _bytesTransferred;
    [ObservableProperty] private long _totalBytes;
    [ObservableProperty] private string _currentFile = string.Empty;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private double _transferSpeedBytesPerSec;
    [ObservableProperty] private int _filesProcessed;
    [ObservableProperty] private int _totalFiles;
    [ObservableProperty] private DateTimeOffset _startedAt = DateTimeOffset.UtcNow;
    [ObservableProperty] private DateTimeOffset? _finishedAt;

    public string SpeedDisplay => FileItem.FormatSize((long)TransferSpeedBytesPerSec) + "/s";

    public CancellationTokenSource CancellationSource { get; } = new();
    public CancellationToken CancellationToken => CancellationSource.Token;

    public TimeSpan Duration => (FinishedAt ?? DateTimeOffset.UtcNow) - StartedAt;
}

using CommunityToolkit.Mvvm.ComponentModel;

namespace AetherExplorer.Core.Models;

public enum BookmarkKind { Local, Network, Sftp, S3, MTP }

public sealed partial class BookmarkItem : ObservableObject
{
    [ObservableProperty] private string _label = string.Empty;
    [ObservableProperty] private string _path  = string.Empty;
    [ObservableProperty] private BookmarkKind _kind = BookmarkKind.Local;
    [ObservableProperty] private string _iconKey = "folder-bookmark";
    [ObservableProperty] private bool _isPinned;

    public override string ToString() => $"{Label} → {Path}";
}

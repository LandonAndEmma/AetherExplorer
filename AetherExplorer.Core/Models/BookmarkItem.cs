using CommunityToolkit.Mvvm.ComponentModel;

namespace AetherExplorer.Core.Models;

/// <summary>
/// Types of bookmark locations.
/// </summary>
public enum BookmarkKind 
{ 
    /// <summary>Local file system bookmark.</summary>
    Local, 
    
    /// <summary>Network location bookmark.</summary>
    Network, 
    
    /// <summary>SFTP server bookmark.</summary>
    Sftp, 
    
    /// <summary>AWS S3 bucket bookmark.</summary>
    S3, 
    
    /// <summary>MTP (Media Transfer Protocol) device bookmark.</summary>
    MTP 
}

public sealed partial class BookmarkItem : ObservableObject
{
    [ObservableProperty] private string _label = string.Empty;
    [ObservableProperty] private string _path = string.Empty;
    [ObservableProperty] private BookmarkKind _kind = BookmarkKind.Local;
    [ObservableProperty] private string _iconKey = "folder-bookmark";
    [ObservableProperty] private bool _isPinned;

    /// <summary>
    /// Returns the label as the string representation.
    /// </summary>
    /// <returns>The bookmark label.</returns>
    public override string ToString() => Label;
}

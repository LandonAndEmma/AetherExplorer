using CommunityToolkit.Mvvm.ComponentModel;
namespace AetherExplorer.Core.Models;
public sealed record NavigationDriveItem(string DisplayName, string RootPath);
public enum NavigationItemType { Section, Bookmark, Drive }
public sealed partial class NavigationItem : ObservableObject
{
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _path = string.Empty;
    [ObservableProperty] private NavigationItemType _type;
    [ObservableProperty] private bool _isExpanded = true;
    [ObservableProperty] private string _iconGlyph = string.Empty;
    [ObservableProperty] private string? _iconPath;
    public List<NavigationItem> Children { get; } = [];
    public NavigationItem(string name, string path, NavigationItemType type, string iconGlyph = "")
    {
        Name = name;
        Path = path;
        Type = type;
        IconGlyph = iconGlyph;
        if (string.IsNullOrEmpty(iconGlyph))
        {
            IconGlyph = type switch
            {
                NavigationItemType.Section => "\uE70D",
                NavigationItemType.Bookmark => "\uE8B7",
                NavigationItemType.Drive => "\uE8C4",
                _ => "\uE8B7"
            };
        }
    }
    public static NavigationItem CreateSection(string name, string iconGlyph = "\uE70D") =>
        new(name, string.Empty, NavigationItemType.Section, iconGlyph);
    public static NavigationItem CreateBookmark(BookmarkItem bookmark) =>
        new(bookmark.Label, bookmark.Path, NavigationItemType.Bookmark, "\uE8B7");
    public static NavigationItem CreateDrive(NavigationDriveItem drive) =>
        new(drive.DisplayName, drive.RootPath, NavigationItemType.Drive, "\uE8C4");
    public void RefreshIcon() => OnPropertyChanged(nameof(IconPath));
}

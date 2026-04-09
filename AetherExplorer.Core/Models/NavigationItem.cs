using CommunityToolkit.Mvvm.ComponentModel;

namespace AetherExplorer.Core.Models;

/// <summary>
/// Represents a drive item for navigation.
/// </summary>
/// <param name="DisplayName">The display name of the drive.</param>
/// <param name="RootPath">The root path of the drive.</param>
public sealed record NavigationDriveItem(string DisplayName, string RootPath);

/// <summary>
/// Types of navigation items in the tree view.
/// </summary>
public enum NavigationItemType
{
    /// <summary>A section header item.</summary>
    Section,
    /// <summary>A bookmark item.</summary>
    Bookmark,
    /// <summary>A drive item.</summary>
    Drive
}

/// <summary>
/// Represents a navigation item in the tree view.
/// </summary>
public sealed partial class NavigationItem : ObservableObject
{
    /// <summary>
    /// The display name of the navigation item.
    /// </summary>
    [ObservableProperty] private string _name = string.Empty;
    
    /// <summary>
    /// The path associated with this navigation item.
    /// </summary>
    [ObservableProperty] private string _path = string.Empty;
    
    /// <summary>
    /// The type of navigation item.
    /// </summary>
    [ObservableProperty] private NavigationItemType _type;
    
    /// <summary>
    /// Whether this item is expanded in the tree view.
    /// </summary>
    [ObservableProperty] private bool _isExpanded = true;
    
    /// <summary>
    /// The icon glyph for this item.
    /// </summary>
    [ObservableProperty] private string _iconGlyph = string.Empty;

    /// <summary>
    /// Child items of this navigation item.
    /// </summary>
    public List<NavigationItem> Children { get; } = [];

    /// <summary>
    /// Initializes a new navigation item.
    /// </summary>
    /// <param name="name">The display name.</param>
    /// <param name="path">The associated path.</param>
    /// <param name="type">The type of navigation item.</param>
    /// <param name="iconGlyph">The icon glyph (optional).</param>
    public NavigationItem(string name, string path, NavigationItemType type, string iconGlyph = "")
    {
        Name = name;
        Path = path;
        Type = type;
        IconGlyph = iconGlyph;

        // Set default icons based on type
        if (string.IsNullOrEmpty(iconGlyph))
        {
            IconGlyph = type switch
            {
                NavigationItemType.Section => "\uE70D", // ChevronDown
                NavigationItemType.Bookmark => "\uE8B7", // Folder
                NavigationItemType.Drive => "\uE8C4", // Drive
                _ => "\uE8B7"
            };
        }
    }

    /// <summary>
    /// Creates a new section navigation item.
    /// </summary>
    /// <param name="name">The section name.</param>
    /// <param name="iconGlyph">The icon glyph (defaults to chevron).</param>
    /// <returns>A new section navigation item.</returns>
    public static NavigationItem CreateSection(string name, string iconGlyph = "\uE70D")
    {
        return new NavigationItem(name, string.Empty, NavigationItemType.Section, iconGlyph);
    }

    /// <summary>
    /// Creates a new bookmark navigation item.
    /// </summary>
    /// <param name="bookmark">The bookmark item.</param>
    /// <returns>A new bookmark navigation item.</returns>
    public static NavigationItem CreateBookmark(BookmarkItem bookmark)
    {
        return new NavigationItem(bookmark.Label, bookmark.Path, NavigationItemType.Bookmark, "\uE8B7");
    }

    /// <summary>
    /// Creates a new drive navigation item.
    /// </summary>
    /// <param name="drive">The drive information.</param>
    /// <returns>A new drive navigation item.</returns>
    public static NavigationItem CreateDrive(NavigationDriveItem drive)
    {
        return new NavigationItem(drive.DisplayName, drive.RootPath, NavigationItemType.Drive, "\uE8C4");
    }
}

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using AetherExplorer.Core.Interfaces;
using AetherExplorer.Core.Models;

namespace AetherExplorer.UI.ViewModels;

public sealed partial class NavigationPaneViewModel : ObservableObject
{
    private readonly IBookmarkService _bookmarks;
    private readonly IFileSystemProvider _fs;
    private readonly MainWindowViewModel _parent;
    private bool _isUserSelection = false;

    public ObservableCollection<NavigationItem> RootItems { get; } = [];
    [ObservableProperty] private NavigationItem? _selectedItem;

    // Keep the old collections for compatibility but they won't be used in UI
    public ObservableCollection<BookmarkItem> QuickAccess { get; } = [];
    public ObservableCollection<NavigationDriveItem> Drives { get; } = [];
    [ObservableProperty] private BookmarkItem? _selectedBookmark;
    [ObservableProperty] private NavigationDriveItem? _selectedDrive;

    public NavigationPaneViewModel(IBookmarkService bookmarks, IFileSystemProvider fs, MainWindowViewModel parent)
    {
        _bookmarks = bookmarks;
        _fs = fs;
        _parent = parent;

        _ = LoadAsync();
    }

    partial void OnSelectedItemChanged(NavigationItem? value)
    {
        if (value != null)
        {
            _isUserSelection = true; // Mark this as a user selection

            // Clear old selection properties for compatibility
            SelectedBookmark = null;
            SelectedDrive = null;

            // Navigate based on item type
            switch (value.Type)
            {
                case NavigationItemType.Bookmark:
                    SelectedBookmark = QuickAccess.FirstOrDefault(b => b.Path == value.Path);
                    _ = _parent.NavigateAsync(value.Path);
                    break;
                case NavigationItemType.Drive:
                    SelectedDrive = Drives.FirstOrDefault(d => d.RootPath == value.Path);
                    _ = _parent.NavigateAsync(value.Path);
                    break;
                case NavigationItemType.Section:
                    // Navigate to show section contents in main file viewer
                    NavigateToSection(value);
                    break;
            }
        }
    }

    // Keep old selection handlers for compatibility but without navigation calls
    partial void OnSelectedBookmarkChanged(BookmarkItem? value)
    {
        if (value != null)
        {
            _isUserSelection = true;
            SelectedDrive = null;
            // Navigation is now handled by OnSelectedItemChanged
        }
    }

    partial void OnSelectedDriveChanged(NavigationDriveItem? value)
    {
        if (value != null)
        {
            _isUserSelection = true;
            SelectedBookmark = null;
            // Navigation is now handled by OnSelectedItemChanged
        }
    }

    public void UpdateSelectionForPath(string currentPath)
    {
        if (string.IsNullOrWhiteSpace(currentPath) || _isUserSelection)
            return;

        var normalizedPath = currentPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        // Find matching navigation item in the tree
        NavigationItem? matchingItem = null;

        foreach (var rootItem in RootItems)
        {
            matchingItem = FindNavigationItem(rootItem, normalizedPath);
            if (matchingItem != null) break;
        }

        if (matchingItem != null)
        {
            SelectedItem = matchingItem;
        }
        else
        {
            // Clear all selections
            SelectedItem = null;
            SelectedBookmark = null;
            SelectedDrive = null;
        }
    }

    private NavigationItem? FindNavigationItem(NavigationItem item, string normalizedPath)
    {
        // First, recursively check children for exact matches
        foreach (var child in item.Children)
        {
            var match = FindNavigationItem(child, normalizedPath);
            if (match != null) return match;
        }

        // Check if this item matches exactly
        if (!string.IsNullOrEmpty(item.Path) &&
            string.Equals(item.Path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                          normalizedPath, StringComparison.OrdinalIgnoreCase))
        {
            return item;
        }

        // Only check "starts with" for drives if no exact match was found
        if (item.Type == NavigationItemType.Drive && !string.IsNullOrEmpty(item.Path) &&
            normalizedPath.StartsWith(item.Path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                                   StringComparison.OrdinalIgnoreCase))
        {
            return item;
        }

        return null;
    }

    public void ClearUserSelectionFlag()
    {
        _isUserSelection = false;
    }

    private void NavigateToSection(NavigationItem section)
    {
        var virtualItems = new List<FileItem>();

        switch (section.Name)
        {
            case "Quick access":
                // Create virtual items for Quick Access bookmarks
                foreach (var bookmark in QuickAccess)
                {
                    var item = new FileItem
                    {
                        Name = bookmark.Label,
                        FullPath = bookmark.Path,
                        IsDirectory = true,
                        IsHidden = false,
                        IsSymLink = false,
                        Size = 0,
                        DateCreated = DateTime.Now,
                        DateModified = DateTime.Now,
                        DateAccessed = DateTime.Now,
                        Owner = string.Empty,
                        Permissions = string.Empty,
                        IconKey = "\uE8B7" // Folder icon
                    };
                    virtualItems.Add(item);
                }
                break;

            case "This PC":
                // Create virtual items for drives
                foreach (var drive in Drives)
                {
                    var item = new FileItem
                    {
                        Name = drive.DisplayName,
                        FullPath = drive.RootPath,
                        IsDirectory = true,
                        IsHidden = false,
                        IsSymLink = false,
                        Size = 0,
                        DateCreated = DateTime.Now,
                        DateModified = DateTime.Now,
                        DateAccessed = DateTime.Now,
                        Owner = string.Empty,
                        Permissions = string.Empty,
                        IconKey = "\uE8C4" // Drive icon
                    };
                    virtualItems.Add(item);
                }
                break;
        }

        // Navigate to virtual directory
        _ = NavigateToVirtualDirectory(section.Name, virtualItems);
    }

    private Task NavigateToVirtualDirectory(string sectionName, List<FileItem> items)
    {
        // Create a temporary virtual path for the section
        var virtualPath = $"virtual://{sectionName}";

        // We need to use a special navigation method that can handle virtual items
        // For now, we'll create a custom navigation approach
        if (_parent.SelectedTab is not null)
        {
            // Clear current items and add virtual items
            _parent.SelectedTab.Items.Clear();
            foreach (var item in items)
            {
                _parent.SelectedTab.Items.Add(item);
            }

            // Update the tab header and current path
            _parent.SelectedTab.CurrentPath = virtualPath;
            _parent.SelectedTab.Header = sectionName;
            _parent.SelectedTab.ItemCount = items.Count;
            _parent.SelectedTab.UpdateSelectionSummary();
        }

        return Task.CompletedTask;
    }

    private async Task LoadAsync()
    {
        // Load bookmarks
        var bms = await _bookmarks.LoadAsync();
        foreach (var b in bms) QuickAccess.Add(b);

        // Load drives
        var drives = await _fs.GetDrivesAsync();
        foreach (var d in drives) Drives.Add(ToNavigationDrive(d));

        // Build tree structure
        BuildTreeStructure();
    }

    private void BuildTreeStructure()
    {
        RootItems.Clear();

        // Create Quick Access section
        var quickAccessSection = NavigationItem.CreateSection("Quick access", "\uE70D");
        foreach (var bookmark in QuickAccess)
        {
            quickAccessSection.Children.Add(NavigationItem.CreateBookmark(bookmark));
        }
        RootItems.Add(quickAccessSection);

        // Create This PC section
        var thisPcSection = NavigationItem.CreateSection("This PC", "\uE70D");
        foreach (var drive in Drives)
        {
            thisPcSection.Children.Add(NavigationItem.CreateDrive(drive));
        }
        RootItems.Add(thisPcSection);
    }

    private static NavigationDriveItem ToNavigationDrive(DriveInfo d)
    {
        var root = d.RootDirectory.FullName.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var isWindows = OperatingSystem.IsWindows();

        string display;
        if (isWindows)
        {
            // Windows: Show as "VolumeLabel (C:)" or just "C:"
            var letter = string.IsNullOrEmpty(root) ? d.Name.TrimEnd('\\', '/') : root;
            if (!letter.EndsWith(':'))
            {
                letter += ":";
            }

            display = string.IsNullOrWhiteSpace(d.VolumeLabel)
                ? letter
                : $"{d.VolumeLabel} ({letter})";
        }
        else
        {
            // Linux/Unix: Show as "2.0 TB Volume" or "3.9 GB Volume" etc.
            string sizeDisplay;
            try
            {
                sizeDisplay = FormatDriveSize(d.TotalSize);
            }
            catch
            {
                sizeDisplay = "Unknown";
            }

            display = $"{sizeDisplay} Volume";
        }

        return new NavigationDriveItem(display, d.RootDirectory.FullName);
    }

    private static string FormatDriveSize(long bytes)
    {
        return bytes switch
        {
            < 1_024 => $"{bytes} B",
            < 1_048_576 => $"{bytes / 1_024.0:F1} KB",
            < 1_073_741_824 => $"{bytes / 1_048_576.0:F1} MB",
            < 1_099_511_627_776L => $"{bytes / 1_073_741_824.0:F1} GB",
            _ => $"{bytes / 1_099_511_627_776.0:F1} TB"
        };
    }
}
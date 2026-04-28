using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using AetherExplorer.Core.Interfaces;
using AetherExplorer.Core.Models;
namespace AetherExplorer.UI.ViewModels;
public sealed partial class NavigationPaneViewModel : ObservableObject
{
    private readonly IBookmarkService _bookmarks;
    private readonly IFileSystemProvider _fs;
    private readonly IIconService _icons;
    private readonly IThemeService _themeService;
    private readonly MainWindowViewModel _parent;
    private bool _isUserSelection = false;
    public ObservableCollection<NavigationItem> RootItems { get; } = [];
    [ObservableProperty] private NavigationItem? _selectedItem;
    public ObservableCollection<BookmarkItem> QuickAccess { get; } = [];
    public ObservableCollection<NavigationDriveItem> Drives { get; } = [];
    [ObservableProperty] private BookmarkItem? _selectedBookmark;
    [ObservableProperty] private NavigationDriveItem? _selectedDrive;
    public NavigationPaneViewModel(IBookmarkService bookmarks, IFileSystemProvider fs, IIconService icons, IThemeService themeService, MainWindowViewModel parent)
    {
        _bookmarks = bookmarks;
        _fs = fs;
        _icons = icons;
        _themeService = themeService;
        _parent = parent;
        _themeService.ThemeChanged += OnThemeChanged;
        _ = LoadDrivesAndBookmarksAsync();
    }
    private void OnThemeChanged(object? sender, string theme)
    {
        RefreshAllIcons(RootItems);
    }
    private void RefreshAllIcons(IEnumerable<NavigationItem> items)
    {
        foreach (var item in items)
        {
            item.RefreshIcon();
            if (item.Children.Count > 0)
            {
                RefreshAllIcons(item.Children);
            }
        }
    }
    public async Task LoadDrivesAndBookmarksAsync()
    {
        QuickAccess.Clear();
        Drives.Clear();
        var bms = await _bookmarks.LoadAsync();
        foreach (var b in bms) QuickAccess.Add(b);
        var drives = await _fs.GetDrivesAsync();
        var physicalDrives = drives.Where(drive => IsPhysicalDrive(drive)).OrderBy(d => d.Name);
        foreach (var d in physicalDrives)
        {
            var navDrive = ToNavigationDrive(d);
            Drives.Add(navDrive);
        }
        BuildTreeStructure();
    }
    partial void OnSelectedItemChanged(NavigationItem? value)
    {
        if (value != null)
        {
            _isUserSelection = true;
            SelectedBookmark = null;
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
                    _ = NavigateToSectionAsync(value);
                    break;
            }
        }
    }
    partial void OnSelectedBookmarkChanged(BookmarkItem? value)
    {
        if (value != null)
        {
            _isUserSelection = true;
            SelectedDrive = null;
        }
    }
    partial void OnSelectedDriveChanged(NavigationDriveItem? value)
    {
        if (value != null)
        {
            _isUserSelection = true;
            SelectedBookmark = null;
        }
    }
    public void UpdateSelectionForPath(string currentPath)
    {
        if (string.IsNullOrWhiteSpace(currentPath) || _isUserSelection)
            return;
        var normalizedPath = currentPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        NavigationItem? matchingItem = null;
        foreach (var rootItem in RootItems)
        {
            matchingItem = FindNavigationItem(rootItem, normalizedPath);
            if (matchingItem != null) break;
        }
        if (matchingItem != null)
        {
            var exactMatch = matchingItem.Path?.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) == normalizedPath;
            var isVirtual = normalizedPath.StartsWith("virtual://");
            if (exactMatch || isVirtual)
            {
                SelectedItem = matchingItem;
            }
        }
        else
        {
            SelectedItem = null;
            SelectedBookmark = null;
            SelectedDrive = null;
        }
    }
    private NavigationItem? FindNavigationItem(NavigationItem item, string normalizedPath)
    {
        foreach (var child in item.Children)
        {
            var match = FindNavigationItem(child, normalizedPath);
            if (match != null) return match;
        }
        if (!string.IsNullOrEmpty(item.Path) &&
            string.Equals(item.Path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                          normalizedPath, StringComparison.OrdinalIgnoreCase))
        {
            return item;
        }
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
    public async Task NavigateToSectionAsync(NavigationItem section)
    {
        var virtualItems = new List<FileItem>();
        switch (section.Name)
        {
            case "Quick access":
                foreach (var bookmark in QuickAccess)
                {
                    var iconPath = await _icons.GetIconPathAsync(bookmark.Path, 48, preferSymbolic: false);
                    
                    // Calculate folder and file counts for the bookmark path
                    long folderCount = 0;
                    long fileCount = 0;
                    try
                    {
                        if (Directory.Exists(bookmark.Path))
                        {
                            var dirInfo = new DirectoryInfo(bookmark.Path);
                            folderCount = dirInfo.GetDirectories().Length;
                            fileCount = dirInfo.GetFiles().Length;
                        }
                    }
                    catch
                    {
                        // If we can't access the path, keep counts as 0
                    }
                    
                    var item = new FileItem
                    {
                        Name = bookmark.Label,
                        FullPath = bookmark.Path,
                        IsDirectory = true,
                        IsHidden = false,
                        IsSymLink = false,
                        Size = ((long)(uint)folderCount << 32) | (uint)fileCount,
                        DateCreated = DateTime.Now,
                        DateModified = DateTime.Now,
                        DateAccessed = DateTime.Now,
                        Owner = string.Empty,
                        Permissions = string.Empty,
                        IconKey = "\uE8B7",
                        IconPath = iconPath
                    };
                    virtualItems.Add(item);
                }
                break;
            case "This PC":
                var sortedDrives = Drives.OrderBy(d => d.DisplayName).ToList();
                foreach (var drive in sortedDrives)
                {
                    var iconPath = await _icons.GetIconPathAsync(drive.RootPath, 48, preferSymbolic: false);
                    
                    // Calculate folder and file counts for the drive root
                    long folderCount = 0;
                    long fileCount = 0;
                    try
                    {
                        if (Directory.Exists(drive.RootPath))
                        {
                            var dirInfo = new DirectoryInfo(drive.RootPath);
                            folderCount = dirInfo.GetDirectories().Length;
                            fileCount = dirInfo.GetFiles().Length;
                        }
                    }
                    catch
                    {
                        // If we can't access the drive, keep counts as 0
                    }
                    
                    var item = new FileItem
                    {
                        Name = drive.DisplayName,
                        FullPath = drive.RootPath,
                        IsDirectory = true,
                        IsHidden = false,
                        IsSymLink = false,
                        Size = ((long)(uint)folderCount << 32) | (uint)fileCount,
                        DateCreated = DateTime.Now,
                        DateModified = DateTime.Now,
                        DateAccessed = DateTime.Now,
                        Owner = string.Empty,
                        Permissions = string.Empty,
                        IconKey = "\uE8C4",
                        IconPath = iconPath
                    };
                    virtualItems.Add(item);
                }
                break;
        }
        await NavigateToVirtualDirectoryAsync(section.Name, virtualItems);
    }
    private async Task NavigateToVirtualDirectoryAsync(string sectionName, List<FileItem> items)
    {
        var virtualPath = $"virtual://{sectionName}";
        if (_parent.SelectedTab is not null)
        {
            _parent.SelectedTab.Items.Clear();
            foreach (var item in items)
            {
                _parent.SelectedTab.Items.Add(item);
            }
            _parent.SelectedTab.CurrentPath = virtualPath;
            _parent.SelectedTab.Header = sectionName;
            _parent.SelectedTab.ItemCount = items.Count;
            _parent.SelectedTab.UpdateSelectionSummary();
        }
        await Task.CompletedTask;
    }
    private async Task BuildTreeStructureAsync()
    {
        var quickExpanded = RootItems.FirstOrDefault(x =>
            x.Type == NavigationItemType.Section &&
            string.Equals(x.Name, "Quick access", StringComparison.OrdinalIgnoreCase))?.IsExpanded ?? true;
        var thisPcExpanded = RootItems.FirstOrDefault(x =>
            x.Type == NavigationItemType.Section &&
            string.Equals(x.Name, "This PC", StringComparison.OrdinalIgnoreCase))?.IsExpanded ?? true;
        RootItems.Clear();
        var quickAccessSection = NavigationItem.CreateSection("Quick access", "\uE70D");
        quickAccessSection.IsExpanded = quickExpanded;
        quickAccessSection.IconPath = null;
        foreach (var bookmark in QuickAccess)
        {
            var bookmarkItem = NavigationItem.CreateBookmark(bookmark);
            bookmarkItem.IconPath = await _icons.GetIconPathAsync(bookmark.Path, 16, preferSymbolic: true);
            quickAccessSection.Children.Add(bookmarkItem);
        }
        RootItems.Add(quickAccessSection);
        var thisPcSection = NavigationItem.CreateSection("This PC", "\uE70D");
        thisPcSection.IsExpanded = thisPcExpanded;
        thisPcSection.IconPath = null;
        foreach (var drive in Drives)
        {
            var driveItem = new NavigationItem(drive.DisplayName, drive.RootPath, NavigationItemType.Drive, "\uE8C4");
            driveItem.IconPath = await _icons.GetIconPathAsync(drive.RootPath, 16, preferSymbolic: true);
            thisPcSection.Children.Add(driveItem);
        }
        RootItems.Add(thisPcSection);
    }
    private void BuildTreeStructure()
    {
#pragma warning disable CS4014
        _ = BuildTreeStructureAsync();
#pragma warning restore CS4014
    }
    private static NavigationDriveItem ToNavigationDrive(DriveInfo d)
    {
        string sizeDisplay;
        try
        {
            sizeDisplay = FormatDriveSize(d.TotalSize);
        }
        catch
        {
            sizeDisplay = "Unknown";
        }
        var display = $"{sizeDisplay} Volume";
        return new NavigationDriveItem(display, d.RootDirectory.FullName);
    }
    private static bool IsPhysicalDrive(System.IO.DriveInfo drive)
    {
        try
        {
            // On Linux, filter out system/virtual mount points
            if (Environment.OSVersion.Platform == PlatformID.Unix)
            {
                var mountPoint = drive.Name;
                
                // Exclude system mount points that Windows wouldn't show
                var excludedMounts = new[]
                {
                    "/proc", "/sys", "/dev", "/run", "/tmp",
                    "/boot/efi", "/dev/hugepages", "/dev/mqueue", 
                    "/dev/pts", "/dev/shm", "/proc/sys/fs/binfmt_misc",
                    "/run/credentials", "/run/user", "/run/lock",
                    "/sys/firmware/efi/efivars", "/sys/fs/bpf",
                    "/sys/fs/cgroup", "/sys/fs/fuse/connections",
                    "/sys/fs/pstore", "/sys/kernel/config",
                    "/sys/kernel/debug", "/sys/kernel/security",
                    "/sys/kernel/tracing", "/run/user/1000/gvfs"
                };
                
                // Check if mount point starts with any excluded paths
                foreach (var excluded in excludedMounts)
                {
                    if (mountPoint.StartsWith(excluded))
                        return false;
                }
                
                // Only include actual physical drives or their main partitions
                // Include root filesystem and other real storage
                return drive.DriveType == DriveType.Fixed || 
                       drive.DriveType == DriveType.Removable ||
                       drive.DriveType == DriveType.Network;
            }
            
            // On Windows, include most drive types except RAM disks
            return drive.DriveType != DriveType.Ram;
        }
        catch
        {
            return false;
        }
    }
    
    private static string FormatDriveSize(long bytes)
    {
        return bytes switch
        {
            < 1_024 => $"{bytes} B",
            < 1_048_576 => $"{bytes / 1_024.0:F1} KB",
            < 1_073_741_824 => $"{bytes / 1_073_741_824.0:F1} GB",
            < 1_099_511_627_776L => $"{bytes / 1_073_741_824.0:F1} GB",
            _ => $"{bytes / 1_099_511_627_776.0:F1} TB"
        };
    }
}


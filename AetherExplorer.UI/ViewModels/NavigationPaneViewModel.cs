using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AetherExplorer.Core.Interfaces;
using AetherExplorer.Core.Models;

namespace AetherExplorer.UI.ViewModels;

public sealed partial class NavigationPaneViewModel : ObservableObject
{
    private readonly IBookmarkService _bookmarks;
    private readonly IFileSystemProvider _fs;
    private readonly MainWindowViewModel _main;

    public ObservableCollection<BookmarkItem> QuickAccess { get; } = [];
    public ObservableCollection<DriveInfo> Drives { get; } = [];
    [ObservableProperty] private BookmarkItem? _selectedBookmark;
    [ObservableProperty] private DriveInfo? _selectedDrive;

    public NavigationPaneViewModel(IBookmarkService bookmarks, IFileSystemProvider fs, MainWindowViewModel main)
    {
        _bookmarks = bookmarks;
        _fs = fs;
        _main = main;

        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        var bms = await _bookmarks.LoadAsync();
        foreach (var b in bms) QuickAccess.Add(b);

        var drives = await _fs.GetDrivesAsync();
        foreach (var d in drives) Drives.Add(d);
    }

    [RelayCommand]
    public async Task NavigateTo(object item)
    {
        var path = item switch
        {
            BookmarkItem b => b.Path,
            DriveInfo d => d.RootDirectory.FullName,
            _ => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
        };
        await _main.NavigateAsync(path);
    }

    public object? SelectedItem => (object?)SelectedBookmark ?? SelectedDrive;
}
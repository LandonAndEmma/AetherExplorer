using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AetherExplorer.Core.Interfaces;
using AetherExplorer.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using AetherExplorer.UI.Views;
namespace AetherExplorer.UI.ViewModels;
public sealed partial class TabViewModel : ObservableObject
{
    private readonly IFileSystemProvider _fs;
    private readonly IClipboardService _clipboard;
    private readonly IRecentFilesService _recents;
    private readonly ISearchService _search;
    private readonly IIconService _icons;
    private readonly MainWindowViewModel _parent;
    private readonly IThumbnailService _thumbs;
    public ObservableCollection<FileItem> Items { get; } = [];
    [ObservableProperty] private FileItem? _selectedItem;
    [ObservableProperty] private string _currentPath = string.Empty;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _isSearchMode;
    [ObservableProperty] private string _header = "Home";
    [ObservableProperty] private int _itemCount;
    [ObservableProperty] private string _selectionSummary = "0 items selected";
    private IDisposable? _watcherSubscription;
    private readonly Stack<string> _backHistory = new();
    private readonly Stack<string> _forwardHistory = new();
    public TabViewModel(IFileSystemProvider fs, IClipboardService clipboard, IRecentFilesService recents, ISearchService search, MainWindowViewModel parent)
    {
        _fs = fs; _clipboard = clipboard; _recents = recents; _search = search; _parent = parent;
        _icons = App.Services.GetRequiredService<IIconService>();
        _thumbs = App.Services.GetRequiredService<IThumbnailService>();
    }
    [RelayCommand]
    public async Task NavigateAsync(string path)
    { if (!string.IsNullOrWhiteSpace(CurrentPath) && !string.Equals(CurrentPath, path, StringComparison.OrdinalIgnoreCase)) { _backHistory.Push(CurrentPath); _forwardHistory.Clear(); } await NavigateCoreAsync(path); }
    private async Task NavigateCoreAsync(string path)
    {
        if (IsVirtualPath(path)) { CurrentPath = path; Header = path["virtual://".Length..]; return; }
        CurrentPath = path;
        Header = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar)) is { Length: > 0 } name ? name : path;
        IsSearchMode = false; IsLoading = true; Items.Clear();
        var items = new List<FileItem>();
        await foreach (var item in _fs.EnumerateAsync(path))
            items.Add(item);
        items = items.OrderByDescending(x => x.IsDirectory)
                     .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                     .ToList();
        foreach (var item in items)
        {
            var thumbnailTask = _thumbs.GetThumbnailAsync(item.FullPath);
            var iconTask = _icons.GetIconPathAsync(item.FullPath, 48);
            await Task.WhenAll(thumbnailTask, iconTask);
            item.Thumbnail = thumbnailTask.Result;
            item.IconPath = iconTask.Result;
            Items.Add(item);
        }
        ItemCount = Items.Count; UpdateSelectionSummary(); IsLoading = false; _recents.RecordAccess(path);
        _watcherSubscription?.Dispose(); _watcherSubscription = _fs.WatchDirectory(path).Subscribe(change => _parent.SetStatus($"Changed: {change.Kind} {change.Path}"));
    }
    [RelayCommand] public async Task RunSearchAsync(SearchQuery query) { IsSearchMode = true; Items.Clear(); await foreach (var item in _search.SearchAsync(query)) Items.Add(item); ItemCount = Items.Count; UpdateSelectionSummary(); }
    public void ClearSearch() { IsSearchMode = false; _ = NavigateAsync(CurrentPath); }
    [RelayCommand] public async Task RefreshAsync() => await NavigateAsync(CurrentPath);
    [RelayCommand] public async Task GoBackAsync() { if (_backHistory.Count == 0) return; var target = _backHistory.Pop(); if (!string.IsNullOrWhiteSpace(CurrentPath)) _forwardHistory.Push(CurrentPath); await NavigateCoreAsync(target); }
    [RelayCommand] public async Task GoForwardAsync() { if (_forwardHistory.Count == 0) return; var target = _forwardHistory.Pop(); if (!string.IsNullOrWhiteSpace(CurrentPath)) _backHistory.Push(CurrentPath); await NavigateCoreAsync(target); }
    [RelayCommand] public async Task GoUpAsync() { if (string.IsNullOrWhiteSpace(CurrentPath)) return; var parent = Directory.GetParent(CurrentPath); if (parent is null) return; await NavigateAsync(parent.FullName); }
    [RelayCommand] public async Task CreateFolderAsync() { var item = await _fs.CreateFolderAsync(CurrentPath, "New Folder"); Items.Add(item); }
    [RelayCommand]
    public void ShowRenameDialog()
    {
        if (SelectedItem is null) return; if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && desktop.MainWindow is not null)
        {
            var dialog = new RenameDialog(); var originalName = SelectedItem.Name;
            dialog.DataContext = new RenameDialogViewModel(_fs, SelectedItem, async () => { await RefreshAsync(); _parent.SetStatus($"Renamed '{originalName}' successfully"); }, _parent.SetStatus);
            dialog.ShowDialog(desktop.MainWindow);
        }
    }
    public void Dispose() => _watcherSubscription?.Dispose();
    partial void OnSelectedItemChanged(FileItem? value) => UpdateSelectionSummary();
    internal void UpdateSelectionSummary() => SelectionSummary = SelectedItem is null ? "0 items selected" : $"1 item selected ({SelectedItem.Name})";
    private static bool IsVirtualPath(string path) => !string.IsNullOrWhiteSpace(path) && path.StartsWith("virtual://");
}

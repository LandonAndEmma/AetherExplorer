using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AetherExplorer.Core.Interfaces;
using AetherExplorer.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.Text.RegularExpressions;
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
    private readonly MainWindowViewModel _parent;
    private readonly IThumbnailService _thumbs;

    public ObservableCollection<FileItem> Items { get; } = [];
    public ObservableCollection<FileItem> SecondPaneItems { get; } = [];

    [ObservableProperty] private FileItem? _selectedItem;
    [ObservableProperty] private FileItem? _selectedSecondItem;
    [ObservableProperty] private string _currentPath = string.Empty;
    [ObservableProperty] private string _secondPanePath = string.Empty;
    [ObservableProperty] private bool _isDualPane;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _isSearchMode;
    [ObservableProperty] private string _header = "Home";
    [ObservableProperty] private string _terminalWorkingDirectory = string.Empty;
    [ObservableProperty] private string _filterQuery = string.Empty;
    [ObservableProperty] private int _itemCount;
    [ObservableProperty] private string _selectionSummary = "0 items selected";

    private IDisposable? _watcherSubscription;
    private readonly Stack<string> _backHistory = new();
    private readonly Stack<string> _forwardHistory = new();

    public TabViewModel(
        IFileSystemProvider fs,
        IClipboardService clipboard,
        IRecentFilesService recents,
        ISearchService search,
        MainWindowViewModel parent)
    {
        _fs = fs;
        _clipboard = clipboard;
        _recents = recents;
        _search = search;
        _parent = parent;
        _thumbs = App.Services.GetRequiredService<IThumbnailService>();

        PropertyChanged += async (s, e) =>
        {
            if (e.PropertyName == nameof(IsDualPane) && IsDualPane && string.IsNullOrEmpty(SecondPanePath))
                await NavigateSecondPaneAsync(CurrentPath);
        };
    }

    [RelayCommand]
    public async Task NavigateAsync(string path)
    {
        if (!string.IsNullOrWhiteSpace(CurrentPath) &&
            !string.Equals(CurrentPath, path, StringComparison.OrdinalIgnoreCase))
        {
            _backHistory.Push(CurrentPath);
            _forwardHistory.Clear();
        }

        await NavigateCoreAsync(path);
    }

    private async Task NavigateCoreAsync(string path)
    {
        CurrentPath = path;
        TerminalWorkingDirectory = path;
        Header = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar)) is { Length: > 0 } name ? name : path;
        IsSearchMode = false;
        IsLoading = true;
        Items.Clear();

        await foreach (var item in _fs.EnumerateAsync(path))
        {
            item.Thumbnail = await _thumbs.GetThumbnailAsync(item.FullPath);
            Items.Add(item);
        }
        ItemCount = Items.Count;
        UpdateSelectionSummary();

        IsLoading = false;
        _recents.RecordAccess(path);

        _watcherSubscription?.Dispose();
        var observable = _fs.WatchDirectory(path);
        _watcherSubscription = observable.Subscribe(change => _parent.SetStatus($"Changed: {change.Kind} {change.Path}"));
    }

    public async Task NavigateSecondPaneAsync(string path)
    {
        SecondPanePath = path;
        SecondPaneItems.Clear();
        await foreach (var item in _fs.EnumerateAsync(path))
            SecondPaneItems.Add(item);
    }

    [RelayCommand]
    public async Task RunSearchAsync(SearchQuery query)
    {
        IsSearchMode = true;
        Items.Clear();
        await foreach (var item in _search.SearchAsync(query))
            Items.Add(item);
        ItemCount = Items.Count;
        UpdateSelectionSummary();
    }

    public void ClearSearch()
    {
        IsSearchMode = false;
        _ = NavigateAsync(CurrentPath);
    }

    [RelayCommand]
    public async Task ApplyFilterAsync()
    {
        if (string.IsNullOrWhiteSpace(FilterQuery))
        {
            await RefreshAsync();
            return;
        }

        IsSearchMode = true;
        var regex = new Regex(FilterQuery, RegexOptions.IgnoreCase | RegexOptions.Compiled);
        var filtered = Items.Where(x => regex.IsMatch(x.Name)).ToList();
        Items.Clear();
        foreach (var item in filtered)
            Items.Add(item);
        ItemCount = Items.Count;
        UpdateSelectionSummary();
    }

    [RelayCommand]
    public async Task RefreshAsync() => await NavigateAsync(CurrentPath);

    [RelayCommand]
    public async Task GoBackAsync()
    {
        if (_backHistory.Count == 0)
            return;

        var target = _backHistory.Pop();
        if (!string.IsNullOrWhiteSpace(CurrentPath))
            _forwardHistory.Push(CurrentPath);
        await NavigateCoreAsync(target);
    }

    [RelayCommand]
    public async Task GoForwardAsync()
    {
        if (_forwardHistory.Count == 0)
            return;

        var target = _forwardHistory.Pop();
        if (!string.IsNullOrWhiteSpace(CurrentPath))
            _backHistory.Push(CurrentPath);
        await NavigateCoreAsync(target);
    }

    [RelayCommand]
    public async Task GoUpAsync()
    {
        if (string.IsNullOrWhiteSpace(CurrentPath))
            return;

        var parent = Directory.GetParent(CurrentPath);
        if (parent is null)
            return;

        await NavigateAsync(parent.FullName);
    }

    [RelayCommand]
    public async Task CreateFolderAsync()
    {
        // DialogHost would be used here in real app - stub for now
        var name = "New Folder"; // replace with DialogHost.Avalonia prompt
        var item = await _fs.CreateFolderAsync(CurrentPath, name);
        Items.Add(item);
    }

    [RelayCommand]
    public async Task CreateFileAsync()
    {
        var name = "New File.txt";
        var item = await _fs.CreateFileAsync(CurrentPath, name);
        Items.Add(item);
    }

    [RelayCommand]
    public void ShowRenameDialog()
    {
        if (SelectedItem is null) return;

        // Find the main window
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var mainWindow = desktop.MainWindow;
            if (mainWindow != null)
            {
                // Create the dialog
                var dialog = new RenameDialog();
                var selectedItem = SelectedItem!;
                var originalName = selectedItem.Name;
                var viewModel = new RenameDialogViewModel(_fs, selectedItem,
                    onSuccess: async () =>
                    {
                        await RefreshAsync();
                        _parent.SetStatus($"Renamed '{originalName}' successfully");
                    },
                    onError: (error) =>
                    {
                        _parent.SetStatus(error);
                    });

                dialog.DataContext = viewModel;

                // Show as modal dialog
                dialog.ShowDialog(mainWindow);
            }
        }
    }

    [RelayCommand]
    public Task OpenTerminalHereAsync()
    {
        var path = string.IsNullOrWhiteSpace(CurrentPath) ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) : CurrentPath;
        try
        {
            var terminals = new[]
            {
                ("x-terminal-emulator", $"--working-directory=\"{path}\""),
                ("gnome-terminal", $"--working-directory=\"{path}\""),
                ("konsole", $"--workdir \"{path}\""),
                ("xfce4-terminal", $"--working-directory=\"{path}\"")
            };
            foreach (var (name, args) in terminals)
            {
                try
                {
                    Process.Start(new ProcessStartInfo { FileName = name, Arguments = args, UseShellExecute = false });
                    return Task.CompletedTask;
                }
                catch
                {
                    // Try next terminal candidate.
                }
            }
        }
        catch
        {
            // Intentionally no-throw: terminal availability varies by distro.
        }
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _watcherSubscription?.Dispose();
    }

    public void ToggleDualPane() => IsDualPane = !IsDualPane;

    partial void OnSelectedItemChanged(FileItem? value) => UpdateSelectionSummary();

    internal void UpdateSelectionSummary()
    {
        SelectionSummary = SelectedItem is null
            ? "0 items selected"
            : $"1 item selected ({SelectedItem.Name})";
    }
}
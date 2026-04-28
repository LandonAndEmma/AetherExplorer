using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AetherExplorer.Core.Interfaces;
using AetherExplorer.Core.Models;
namespace AetherExplorer.UI.ViewModels;
public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly IFileSystemProvider _fs;
    private readonly IBookmarkService _bookmarks;
    private readonly IRecentFilesService _recents;
    private readonly ISearchService _search;
    private readonly IClipboardService _clipboard;
    private readonly ISettingsService _settings;
    private readonly IThemeService _themes;
    private readonly IPluginService _plugins;
    private readonly IIconService _icons;
    public ObservableCollection<TabViewModel> Tabs { get; } = [];
    [ObservableProperty] private TabViewModel? _selectedTab;
    public ObservableCollection<BreadcrumbItem> Breadcrumbs { get; } = [];
    public NavigationPaneViewModel NavigationPane { get; }
    [ObservableProperty] private string _statusText = "Ready";
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private bool _isSearching;
    public ObservableCollection<FileOperation> ActiveOperations { get; } = [];
    [ObservableProperty] private bool _isPreviewPaneOpen = false;
    [ObservableProperty] private bool _isOperationsPanelOpen = false;
    public ObservableCollection<PluginContextAction> PluginContextActions { get; } = [];
    public MainWindowViewModel(IFileSystemProvider fs, IBookmarkService bookmarks, IRecentFilesService recents,
        ISearchService search, IClipboardService clipboard, ISettingsService settings, IThemeService themes,
        IPluginService plugins, IIconService icons)
    {
        _fs = fs; _bookmarks = bookmarks; _recents = recents; _search = search; _clipboard = clipboard;
        _settings = settings; _themes = themes; _plugins = plugins; _icons = icons;
        NavigationPane = new NavigationPaneViewModel(bookmarks, fs, icons, themes, this);
        _ = OpenNewTabAsync(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
    }
    [RelayCommand]
    public async Task OpenNewTabAsync(string? path = null)
    {
        path ??= Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); var tab = new TabViewModel(_fs, _clipboard, _recents, _search, this);
        Tabs.Add(tab); SelectedTab = tab; await tab.NavigateAsync(path); RefreshBreadcrumbs();
    }
    [RelayCommand]
    public void CloseTab(TabViewModel tab)
    { var idx = Tabs.IndexOf(tab); Tabs.Remove(tab); if (Tabs.Count == 0) _ = OpenNewTabAsync(); else SelectedTab = Tabs[Math.Clamp(idx, 0, Tabs.Count - 1)]; }
    [RelayCommand]
    public async Task NavigateAsync(string path)
    {
        if (SelectedTab is not null)
            await SelectedTab.NavigateAsync(path);
        _recents.RecordAccess(path); RefreshBreadcrumbs(); NavigationPane.UpdateSelectionForPath(path); NavigationPane.ClearUserSelectionFlag();
    }
    [RelayCommand]
    public async Task ExecuteSearchAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchQuery) || SelectedTab is null) return; IsSearching = true;
        var query = new SearchQuery(
            Root: SelectedTab.CurrentPath,
            Pattern: SearchQuery,
            IncludeHidden: true);
        await SelectedTab.RunSearchAsync(query);
        IsSearching = false;
    }
    [RelayCommand]
    public void ClearSearch()
    {
        SearchQuery = string.Empty;
        SelectedTab?.ClearSearch();
    }
    [RelayCommand] public void TogglePreviewPane() => IsPreviewPaneOpen = !IsPreviewPaneOpen;
    [RelayCommand] public void ToggleTheme() => _themes.ToggleTheme();
    [RelayCommand]
    public async Task NewFolderAsync()
    {
        if (SelectedTab is null) return;
        await SelectedTab.CreateFolderAsync();
    }
    [RelayCommand]
    public async Task PasteAsync()
    {
        if (SelectedTab is null) return;
        await _clipboard.PasteAsync(SelectedTab.CurrentPath, _fs);
        await SelectedTab.RefreshAsync();
    }
    [RelayCommand]
    public void Copy()
    {
        if (SelectedTab is null) return;
        if (SelectedTab.SelectedItem is null) return;
        var pathsToCopy = new List<string> { SelectedTab.SelectedItem.FullPath };
        _clipboard.SetFiles(pathsToCopy, ClipboardAction.Copy);
        SetStatus($"Copied {pathsToCopy.Count} item(s) to clipboard");
    }
    [RelayCommand]
    public async Task DeleteAsync()
    {
        if (SelectedTab is null || SelectedTab.SelectedItem is null) return;
        var selectedItem = SelectedTab.SelectedItem;
        var itemName = selectedItem.Name;
        try
        {
            await _fs.DeleteAsync(new[] { selectedItem.FullPath });
            await SelectedTab.RefreshAsync();
            SetStatus($"Deleted '{itemName}' successfully");
        }
        catch (Exception ex)
        {
            SetStatus($"Failed to delete '{itemName}': {ex.Message}");
        }
    }
    public void SetStatus(string message) => StatusText = message;
    [RelayCommand]
    public async Task NavigateToBreadcrumbAsync(string path)
    {
        if (!string.IsNullOrWhiteSpace(path))
            await NavigateAsync(path);
    }
    public void TrackOperation(FileOperation op)
    {
        ActiveOperations.Add(op);
        IsOperationsPanelOpen = true;
    }
    public void RemoveOperation(FileOperation op)
    {
        ActiveOperations.Remove(op);
        if (ActiveOperations.Count == 0) IsOperationsPanelOpen = false;
    }
    partial void OnSelectedTabChanged(TabViewModel? value)
    {
        foreach (var tab in Tabs)
            tab.PropertyChanged -= OnTabPropertyChanged;
        if (value is not null)
        {
            value.PropertyChanged += OnTabPropertyChanged;
        }
        RefreshBreadcrumbs();
    }
    private void OnTabPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TabViewModel.CurrentPath))
            RefreshBreadcrumbs();
        else if (e.PropertyName == nameof(TabViewModel.SelectedItem))
        {
            UpdatePluginContextActions();
        }
    }
    private void RefreshBreadcrumbs()
    {
        Breadcrumbs.Clear();
        var path = SelectedTab?.CurrentPath;
        if (string.IsNullOrWhiteSpace(path))
            return;
        var root = Path.GetPathRoot(path);
        if (!string.IsNullOrWhiteSpace(root))
        {
            Breadcrumbs.Add(new BreadcrumbItem("/", root, false, NavigateToBreadcrumbCommand));
        }
        var normalized = path.TrimEnd(Path.DirectorySeparatorChar);
        var rootLength = root?.Length ?? 0;
        if (normalized.Length > rootLength)
        {
            var remainder = normalized[rootLength..].TrimStart(Path.DirectorySeparatorChar);
            var parts = remainder.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
            ;
            var currentPath = root ?? string.Empty;
            var isFirstSegment = true;
            foreach (var part in parts)
            {
                if (isFirstSegment && !string.IsNullOrWhiteSpace(root))
                    currentPath = root + part;
                else if (string.IsNullOrEmpty(currentPath))
                    currentPath = part;
                else
                    currentPath = currentPath + Path.DirectorySeparatorChar + part;
                isFirstSegment = false;
                Breadcrumbs.Add(new BreadcrumbItem(part, currentPath, false, NavigateToBreadcrumbCommand));
            }
        }
        if (Breadcrumbs.Count > 0)
        {
            var last = Breadcrumbs[^1];
            Breadcrumbs[^1] = last with { IsLast = true };
        }
    }
    private void UpdatePluginContextActions()
    {
        PluginContextActions.Clear();
        if (SelectedTab?.SelectedItem is not null)
        {
            var selection = new List<FileItem> { SelectedTab.SelectedItem };
            var pluginActions = _plugins.GetAllContextActions(selection);
            foreach (var action in pluginActions)
            {
                PluginContextActions.Add(action);
            }
        }
    }
    [RelayCommand]
    public async Task ExecutePluginActionAsync(PluginContextAction action)
    {
        if (SelectedTab?.SelectedItem is null) return;
        try
        {
            var items = new List<FileItem> { SelectedTab.SelectedItem };
            await action.ExecuteAsync(items);
            SetStatus($"Executed plugin action: {action.Label}");
        }
        catch
        {
            SetStatus($"Failed to execute plugin action: {action.Label}");
        }
    }
}
public sealed record BreadcrumbItem(string Label, string TargetPath, bool IsLast, ICommand NavigateCommand)
{
    public bool ShowSeparator => !IsLast;
}

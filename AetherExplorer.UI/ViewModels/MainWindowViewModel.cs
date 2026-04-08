using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AetherExplorer.Core.Interfaces;
using AetherExplorer.Core.Models;

namespace AetherExplorer.UI.ViewModels;

/// <summary>
/// Root ViewModel for the main application window.
/// Manages tabs, navigation pane, and global commands.
/// </summary>
public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly IFileSystemProvider _fs;
    private readonly IBookmarkService    _bookmarks;
    private readonly IRecentFilesService _recents;
    private readonly ISearchService      _search;
    private readonly IClipboardService   _clipboard;
    private readonly ISettingsService    _settings;
    private readonly IThemeService       _themes;

    // ── Tabs ───────────────────────────────────────────────────────────────────
    public ObservableCollection<TabViewModel> Tabs { get; } = [];
    [ObservableProperty] private TabViewModel? _selectedTab;
    public ObservableCollection<string> Breadcrumbs { get; } = [];

    // ── Navigation Pane ────────────────────────────────────────────────────────
    public NavigationPaneViewModel NavigationPane { get; }

    // ── Status Bar ─────────────────────────────────────────────────────────────
    [ObservableProperty] private string _statusText = "Ready";
    [ObservableProperty] private bool   _isLoading;

    // ── Search ─────────────────────────────────────────────────────────────────
    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private bool   _isSearching;

    // ── Operations panel ──────────────────────────────────────────────────────
    public ObservableCollection<FileOperation> ActiveOperations { get; } = [];

    // ── Window State ───────────────────────────────────────────────────────────
    [ObservableProperty] private bool _isNavigationPaneOpen = true;
    [ObservableProperty] private bool _isPreviewPaneOpen    = false;
    [ObservableProperty] private bool _isOperationsPanelOpen = false;

    public MainWindowViewModel(
        IFileSystemProvider fs,
        IBookmarkService bookmarks,
        IRecentFilesService recents,
        ISearchService search,
        IClipboardService clipboard,
        ISettingsService settings,
        IThemeService themes)
    {
        _fs        = fs;
        _bookmarks = bookmarks;
        _recents   = recents;
        _search    = search;
        _clipboard = clipboard;
        _settings  = settings;
        _themes    = themes;

        NavigationPane = new NavigationPaneViewModel(bookmarks, fs, this);

        // Open a default tab at Home
        _ = OpenNewTabAsync(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
    }

    // ── Tab Commands ───────────────────────────────────────────────────────────
    [RelayCommand]
    public async Task OpenNewTabAsync(string? path = null)
    {
        path ??= Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var tab = new TabViewModel(_fs, _clipboard, _recents, _search, this);
        Tabs.Add(tab);
        SelectedTab = tab;
        await tab.NavigateAsync(path);
        RefreshBreadcrumbs();
    }

    [RelayCommand]
    public void CloseTab(TabViewModel tab)
    {
        var idx = Tabs.IndexOf(tab);
        Tabs.Remove(tab);
        if (Tabs.Count == 0) _ = OpenNewTabAsync();
        else SelectedTab = Tabs[Math.Clamp(idx, 0, Tabs.Count - 1)];
    }

    [RelayCommand]
    public void DuplicateTab()
    {
        if (SelectedTab is null) return;
        _ = OpenNewTabAsync(SelectedTab.CurrentPath);
    }

    // ── Global Navigation ─────────────────────────────────────────────────────
    [RelayCommand]
    public async Task NavigateAsync(string path)
    {
        if (SelectedTab is not null)
            await SelectedTab.NavigateAsync(path);
        _recents.RecordAccess(path);
        RefreshBreadcrumbs();
    }

    // ── Search ────────────────────────────────────────────────────────────────
    [RelayCommand]
    public async Task ExecuteSearchAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchQuery) || SelectedTab is null) return;
        IsSearching = true;
        var query = new SearchQuery(
            Root: SelectedTab.CurrentPath,
            Pattern: SearchQuery,
            IncludeHidden: _settings.Get("ShowHiddenFiles", false));

        await SelectedTab.RunSearchAsync(query);
        IsSearching = false;
    }

    [RelayCommand]
    public void ClearSearch()
    {
        SearchQuery = string.Empty;
        SelectedTab?.ClearSearch();
    }

    // ── View Toggles ──────────────────────────────────────────────────────────
    [RelayCommand] public void ToggleNavigationPane() => IsNavigationPaneOpen = !IsNavigationPaneOpen;
    [RelayCommand] public void TogglePreviewPane()    => IsPreviewPaneOpen    = !IsPreviewPaneOpen;
    [RelayCommand] public async Task OpenTerminalHereAsync()
    {
        if (SelectedTab is null) return;
        await SelectedTab.OpenTerminalHereAsync();
    }
    [RelayCommand]
    public async Task ToggleSplitViewAsync()
    {
        if (SelectedTab is null) return;
        SelectedTab.ToggleDualPane();
        if (SelectedTab.IsDualPane && string.IsNullOrWhiteSpace(SelectedTab.SecondPanePath))
            await SelectedTab.NavigateSecondPaneAsync(SelectedTab.CurrentPath);
    }

    // ── Global File Commands ──────────────────────────────────────────────────
    [RelayCommand]
    public async Task NewFolderAsync()
    {
        if (SelectedTab is null) return;
        await SelectedTab.CreateFolderAsync();
    }

    [RelayCommand]
    public async Task NewFileAsync()
    {
        if (SelectedTab is null) return;
        await SelectedTab.CreateFileAsync();
    }

    [RelayCommand]
    public async Task PasteAsync()
    {
        if (SelectedTab is null) return;
        await _clipboard.PasteAsync(SelectedTab.CurrentPath, _fs);
        await SelectedTab.RefreshAsync();
    }

    // ── Status Bar Updates ────────────────────────────────────────────────────
    public void SetStatus(string message) => StatusText = message;

    [RelayCommand]
    public async Task NavigateToBreadcrumbAsync(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;
        await NavigateAsync(path);
    }

    // ── Operation Tracking ────────────────────────────────────────────────────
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
            value.PropertyChanged += OnTabPropertyChanged;

        RefreshBreadcrumbs();
    }

    private void OnTabPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TabViewModel.CurrentPath))
            RefreshBreadcrumbs();
    }

    private void RefreshBreadcrumbs()
    {
        Breadcrumbs.Clear();
        var path = SelectedTab?.CurrentPath;
        if (string.IsNullOrWhiteSpace(path))
            return;

        var root = Path.GetPathRoot(path);
        if (!string.IsNullOrWhiteSpace(root))
            Breadcrumbs.Add(root);

        var normalized = path.TrimEnd(Path.DirectorySeparatorChar);
        var rootLength = root?.Length ?? 0;
        var remainder = normalized.Length > rootLength ? normalized[rootLength..] : string.Empty;
        var parts = remainder.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);

        var current = root ?? string.Empty;
        foreach (var part in parts)
        {
            current = string.IsNullOrEmpty(current)
                ? part
                : Path.Combine(current, part);
            Breadcrumbs.Add(current);
        }
    }
}
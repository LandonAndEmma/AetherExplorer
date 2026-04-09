using CommunityToolkit.Mvvm.ComponentModel;

namespace AetherExplorer.Core.Models;

/// <summary>
/// Represents a single browser tab with full navigation history.
/// </summary>
public sealed partial class TabModel : ObservableObject
{
    /// <summary>
    /// The display header for the tab.
    /// </summary>
    [ObservableProperty] private string _header = "New Tab";
    
    /// <summary>
    /// The current navigation path for the main pane.
    /// </summary>
    [ObservableProperty] private string _currentPath = string.Empty;
    
    /// <summary>
    /// Whether dual pane mode is enabled.
    /// </summary>
    [ObservableProperty] private bool _isDualPane;
    
    /// <summary>
    /// The navigation path for the secondary pane.
    /// </summary>
    [ObservableProperty] private string _secondPanePath = string.Empty;

    /// <summary>
    /// Navigation history for backward navigation.
    /// </summary>
    private readonly List<string> _backStack = [];
    
    /// <summary>
    /// Navigation history for forward navigation.
    /// </summary>
    private readonly List<string> _forwardStack = [];

    /// <summary>
    /// Gets whether backward navigation is possible.
    /// </summary>
    /// <returns>True if there are items in back stack.</returns>
    public bool CanGoBack => _backStack.Count > 0;
    
    /// <summary>
    /// Gets whether forward navigation is possible.
    /// </summary>
    /// <returns>True if there are items in forward stack.</returns>
    public bool CanGoForward => _forwardStack.Count > 0;

    /// <summary>
    /// Navigates to the specified path.
    /// </summary>
    /// <param name="newPath">The path to navigate to.</param>
    public void Navigate(string newPath)
    {
        if (!string.IsNullOrWhiteSpace(CurrentPath))
            _backStack.Add(CurrentPath);
        _forwardStack.Clear();
        CurrentPath = newPath;
        Header = Path.GetFileName(newPath) is { Length: > 0 } n ? n : newPath;
        OnPropertyChanged(nameof(CanGoBack));
        OnPropertyChanged(nameof(CanGoForward));
    }

    /// <summary>
    /// Navigates back to the previous location.
    /// </summary>
    /// <returns>The previous path if available, null otherwise.</returns>
    public string? GoBack()
    {
        if (!CanGoBack) return null;
        _forwardStack.Add(CurrentPath);
        CurrentPath = _backStack[^1];
        _backStack.RemoveAt(_backStack.Count - 1);
        Header = Path.GetFileName(CurrentPath) is { Length: > 0 } n ? n : CurrentPath;
        OnPropertyChanged(nameof(CanGoBack));
        OnPropertyChanged(nameof(CanGoForward));
        return CurrentPath;
    }

    /// <summary>
    /// Navigates forward to the next location.
    /// </summary>
    /// <returns>The next path if available, null otherwise.</returns>
    public string? GoForward()
    {
        if (!CanGoForward) return null;
        _backStack.Add(CurrentPath);
        CurrentPath = _forwardStack[^1];
        _forwardStack.RemoveAt(_forwardStack.Count - 1);
        Header = Path.GetFileName(CurrentPath) is { Length: > 0 } n ? n : CurrentPath;
        OnPropertyChanged(nameof(CanGoBack));
        OnPropertyChanged(nameof(CanGoForward));
        return CurrentPath;
    }
}

using CommunityToolkit.Mvvm.ComponentModel;

namespace AetherExplorer.Core.Models;

/// <summary>Represents a single browser tab with full navigation history.</summary>
public sealed partial class TabModel : ObservableObject
{
    [ObservableProperty] private string _header = "New Tab";
    [ObservableProperty] private string _currentPath = string.Empty;
    [ObservableProperty] private bool _isDualPane;
    [ObservableProperty] private string _secondPanePath = string.Empty;

    private readonly List<string> _backStack  = [];
    private readonly List<string> _forwardStack = [];

    public bool CanGoBack    => _backStack.Count  > 0;
    public bool CanGoForward => _forwardStack.Count > 0;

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

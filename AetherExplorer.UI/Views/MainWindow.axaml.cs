using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Input;
using AetherExplorer.Core.Models;
using AetherExplorer.UI.ViewModels;

namespace AetherExplorer.UI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private async void OnItemDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel mw || mw.SelectedTab?.SelectedItem is not FileItem item)
            return;
        if (item.IsDirectory)
            await mw.SelectedTab.NavigateAsync(item.FullPath);
    }

    private async void OnSecondItemDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel mw || mw.SelectedTab?.SelectedSecondItem is not FileItem item)
            return;
        if (item.IsDirectory)
            await mw.SelectedTab.NavigateSecondPaneAsync(item.FullPath);
    }
}
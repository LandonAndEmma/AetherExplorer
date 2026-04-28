using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Input;
using Avalonia.Interactivity;
using AetherExplorer.Core.Models;
using AetherExplorer.Core.Interfaces;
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
        {
            await mw.SelectedTab.NavigateAsync(item.FullPath);
        }
    }
    private void OnContextMenuOpened(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel mw)
        {
            UpdatePluginMenuItems(mw);
        }
    }
    private void UpdatePluginMenuItems(MainWindowViewModel mw)
    {
        var fileListBox = this.FindControl<ListBox>("FileListBox");
        if (fileListBox?.ContextMenu is not { } contextMenu)
            return;
        var pluginItems = contextMenu.Items.OfType<MenuItem>()
            .Where(item => item.Tag is PluginContextAction)
            .ToList();
        foreach (var item in pluginItems)
        {
            contextMenu.Items.Remove(item);
        }
        if (mw.PluginContextActions.Count > 0)
        {
            foreach (var action in mw.PluginContextActions)
            {
                var menuItem = new MenuItem
                {
                    Header = action.Label,
                    Tag = action
                };
                menuItem.Click += OnPluginActionClick;
                contextMenu.Items.Add(menuItem);
            }
        }
    }
    private async void OnPluginActionClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem &&
            menuItem.Tag is PluginContextAction action &&
            DataContext is MainWindowViewModel mw)
        {
            try
            {
                var selection = new List<FileItem> { mw.SelectedTab?.SelectedItem! };
                await action.ExecuteAsync(selection);
                mw.SetStatus($"Executed plugin action: {action.Label}");
            }
            catch (Exception ex)
            {
                mw.SetStatus($"Failed to execute plugin action '{action.Label}': {ex.Message}");
            }
        }
    }
}

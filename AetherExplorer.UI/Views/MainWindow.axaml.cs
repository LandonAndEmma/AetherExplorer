using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Input;
using Avalonia.Threading;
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
        {
            // Check if we're in a virtual directory view
            if (mw.SelectedTab.CurrentPath.StartsWith("virtual://", StringComparison.Ordinal))
            {
                // Navigate to the actual location using the main window's NavigateAsync
                await mw.NavigateAsync(item.FullPath);
            }
            else
            {
                // Normal navigation
                await mw.SelectedTab.NavigateAsync(item.FullPath);
            }
        }
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        // Expand TreeView items after the visual tree is ready.
        if (DataContext is MainWindowViewModel)
        {
            Dispatcher.UIThread.Post(ExpandTreeViewItems, DispatcherPriority.Background);
        }
    }

    private void ExpandTreeViewItems()
    {
        // Find the TreeView and expand all items
        var treeView = this.FindControl<TreeView>("NavigationTreeView");
        if (treeView != null)
        {
            ExpandTreeViewItem(treeView);
        }
    }

    private void ExpandTreeViewItem(ItemsControl itemsControl)
    {
        for (int i = 0; i < itemsControl.ItemCount; i++)
        {
            if (itemsControl.ContainerFromIndex(i) is TreeViewItem treeViewItem)
            {
                treeViewItem.IsExpanded = true;


                // Recursively expand child items
                ExpandTreeViewItem(treeViewItem);
            }
        }
    }
}
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Input;
using AetherExplorer.UI.ViewModels;

namespace AetherExplorer.UI.Views;

public partial class RenameDialog : Window
{
    private RenameDialogViewModel? _subscribedViewModel;

    public RenameDialog()
    {
        InitializeComponent();

        // Handle Enter key in the TextBox
        KeyDown += OnWindowKeyDown;

        // Focus the TextBox when the window loads
        Loaded += OnLoaded;

        // Watch for ShouldClose property changes
        PropertyChanged += OnPropertyChanged;
    }

    private void OnLoaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var textBox = this.FindControl<TextBox>("RenameTextBox");
        if (textBox != null)
        {
            textBox.Focus();
            textBox.SelectAll();
        }
    }

    private void OnPropertyChanged(object? sender, Avalonia.AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == DataContextProperty)
        {
            if (_subscribedViewModel is not null)
                _subscribedViewModel.PropertyChanged -= OnViewModelPropertyChanged;

            if (DataContext is RenameDialogViewModel vm)
            {
                _subscribedViewModel = vm;
                vm.PropertyChanged += OnViewModelPropertyChanged;
            }
        }
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RenameDialogViewModel.ShouldClose) &&
            DataContext is RenameDialogViewModel vm &&
            vm.ShouldClose)
        {
            Close();
        }
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            if (DataContext is RenameDialogViewModel vm)
            {
                vm.RenameCommand.Execute(null);
                e.Handled = true;
            }
        }
        else if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        KeyDown -= OnWindowKeyDown;
        Loaded -= OnLoaded;
        PropertyChanged -= OnPropertyChanged;

        if (_subscribedViewModel is not null)
        {
            _subscribedViewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _subscribedViewModel = null;
        }
    }
}

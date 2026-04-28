using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using AetherExplorer.Core.Interfaces;
using AetherExplorer.UI.ViewModels;
using AetherExplorer.UI.Views;
namespace AetherExplorer.UI;
public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;
    public App(IServiceProvider services)
    {
        Services = services;
    }
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }
    public override void OnFrameworkInitializationCompleted()
    {
        if (Services.GetService(typeof(IThemeService)) is Services.ThemeService themeService)
        {
            themeService.Initialize();
        }
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = Services.GetRequiredService<MainWindowViewModel>()
            };
        }
        base.OnFrameworkInitializationCompleted();
    }
}

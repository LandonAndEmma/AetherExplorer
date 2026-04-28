using Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using AetherExplorer.Core.Interfaces;
using AetherExplorer.Infrastructure;
using AetherExplorer.Infrastructure.FileSystem;
using AetherExplorer.Infrastructure.Search;
using AetherExplorer.Infrastructure.Thumbnails;
using AetherExplorer.Infrastructure.Icons;
using AetherExplorer.UI;
using AetherExplorer.UI.ViewModels;
namespace AetherExplorer.Desktop;
internal class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var host = BuildHost(args);
        host.Start();
        var plugins = host.Services.GetRequiredService<IPluginService>();
        var pluginDir = Path.Combine(AppContext.BaseDirectory, "Plugins");
        plugins.LoadPluginsAsync(pluginDir).GetAwaiter().GetResult();
        AppBuilder.Configure(() => new App(host.Services))
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace()
            .StartWithClassicDesktopLifetime(args);
        host.StopAsync().Wait();
    }
    private static IHost BuildHost(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .UseSerilog((ctx, lc) => lc
                .WriteTo.File("logs/aether.log")
                .MinimumLevel.Information())
            .ConfigureServices(s =>
            {
                s.AddSingleton<IFileSystemProvider, LocalFileSystemProvider>();
                s.AddSingleton<ISearchService, SearchService>();
                s.AddSingleton<IThumbnailService, ThumbnailService>();
                s.AddSingleton<IIconService, FreedesktopIconService>();
                s.AddSingleton<IClipboardService, ClipboardService>();
                s.AddSingleton<IBookmarkService, BookmarkService>();
                s.AddSingleton<IRecentFilesService, RecentFilesService>();
                s.AddSingleton<ISettingsService, JsonSettingsService>();
                s.AddSingleton<IThemeService, AetherExplorer.UI.Services.ThemeService>();
                s.AddSingleton<IPluginService, PluginService>();
                s.AddSingleton<MainWindowViewModel>();
            })
            .Build();
}

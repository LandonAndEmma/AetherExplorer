using AetherExplorer.Core.Interfaces;

namespace AetherExplorer.Infrastructure;

public sealed class ThemeService : IThemeService
{
    public string CurrentTheme { get; private set; } = "FluentDark";
    public IReadOnlyList<string> AvailableThemes { get; } = ["FluentLight", "FluentDark", "Custom"];
    public string? CustomThemePath { get; private set; }

    public event EventHandler<string>? ThemeChanged;

    public async Task LoadThemeAsync(string themeName)
    {
        CurrentTheme = themeName;
        ThemeChanged?.Invoke(this, themeName);
        await Task.CompletedTask;
    }

    public async Task LoadCustomThemeAsync(string axamlFilePath)
    {
        CustomThemePath = axamlFilePath;
        CurrentTheme = "Custom";
        ThemeChanged?.Invoke(this, CurrentTheme);
        await Task.CompletedTask;
    }
}
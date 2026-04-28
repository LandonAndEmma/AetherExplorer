using System.Diagnostics;
using Avalonia;
using Avalonia.Styling;
using AetherExplorer.Core.Interfaces;
using Microsoft.Extensions.Logging;
namespace AetherExplorer.UI.Services;
public class ThemeService : IThemeService
{
    private readonly ILogger<ThemeService> _log;
    private System.Timers.Timer? _timer;
    private bool _isDarkMode;
    public bool IsDarkMode { get => _isDarkMode; set { if (_isDarkMode != value) { _isDarkMode = value; ApplyThemeToAvalonia(); ThemeChanged?.Invoke(this, _isDarkMode ? "Dark" : "Light"); } } }
    public string CurrentTheme => _isDarkMode ? "Dark" : "Light";
    public IReadOnlyList<string> AvailableThemes => ["Light", "Dark"];
    public event EventHandler<string>? ThemeChanged;
    public ThemeService(ILogger<ThemeService> log) { _log = log; _isDarkMode = true; }
    public void Initialize() { DetectSystemTheme(); ApplyThemeToAvalonia(); _timer = new System.Timers.Timer(2000); _timer.Elapsed += (_, _) => CheckForThemeChange(); _timer.Start(); }
    public void DetectSystemTheme()
    { var detectedDark = true; try { var psi = new ProcessStartInfo("gsettings", "get org.gnome.desktop.interface color-scheme") { RedirectStandardOutput = true, UseShellExecute = false }; using var process = Process.Start(psi); if (process != null) { var output = process.StandardOutput.ReadToEnd().Trim(); process.WaitForExit(); detectedDark = output.Contains("dark") || output.Contains("prefer-dark"); } } catch { } _isDarkMode = detectedDark; }
    private void CheckForThemeChange()
    { try { var psi = new ProcessStartInfo("gsettings", "get org.gnome.desktop.interface color-scheme") { RedirectStandardOutput = true, UseShellExecute = false }; using var process = Process.Start(psi); if (process != null) { var output = process.StandardOutput.ReadToEnd().Trim(); process.WaitForExit(); var isDark = output.Contains("dark") || output.Contains("prefer-dark"); if (isDark != _isDarkMode) Avalonia.Threading.Dispatcher.UIThread.Post(() => IsDarkMode = isDark); } } catch { } }
    private void ApplyThemeToAvalonia() { var app = Application.Current; if (app == null) return; var newVariant = _isDarkMode ? ThemeVariant.Dark : ThemeVariant.Light; if (app.RequestedThemeVariant != newVariant) app.RequestedThemeVariant = newVariant; }
    public void ToggleTheme() => IsDarkMode = !IsDarkMode;
    public string GetSymbolicIconColor() => _isDarkMode ? "#FFFFFF" : "#000000";
    public Task LoadThemeAsync(string themeName) { IsDarkMode = themeName == "Dark"; return Task.CompletedTask; }
    public Task LoadCustomThemeAsync(string axamlFilePath) => Task.CompletedTask;
}

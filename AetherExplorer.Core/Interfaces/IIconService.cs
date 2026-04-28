namespace AetherExplorer.Core.Interfaces;
public interface IIconService
{
    Task<string?> GetIconPathAsync(string filePath, int size = 48, bool preferSymbolic = false);
    string GetIconName(string filePath);
    void InvalidateCache(string filePath);
    void ClearCache();
    string CurrentTheme { get; }
}

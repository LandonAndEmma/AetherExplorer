using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AetherExplorer.Core.Models;
using AetherExplorer.Core.Interfaces;
namespace AetherExplorer.UI.ViewModels;
public sealed partial class RenameDialogViewModel : ObservableObject
{
    private readonly IFileSystemProvider _fs;
    private readonly FileItem _itemToRename;
    private readonly Action _onSuccess;
    private readonly Action<string> _onError;
    [ObservableProperty] private string _newName = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _hasStatusMessage = false;
    [ObservableProperty] private bool _shouldClose = false;
    public string Title => $"Rename - {_itemToRename?.Name ?? "File"}";
    public string OriginalName => _itemToRename?.Name ?? "";
    public RenameDialogViewModel(
        IFileSystemProvider fs,
        FileItem itemToRename,
        Action onSuccess,
        Action<string> onError)
    {
        _fs = fs;
        _itemToRename = itemToRename;
        _onSuccess = onSuccess;
        _onError = onError;
        NewName = itemToRename.Name;
    }
    [RelayCommand]
    public async Task RenameAsync()
    {
        if (string.IsNullOrWhiteSpace(NewName))
        {
            SetStatus("Name cannot be empty");
            return;
        }
        if (string.Equals(NewName, _itemToRename.Name, StringComparison.Ordinal))
        {
            _onSuccess();
            ShouldClose = true;
            return;
        }
        try
        {
            await _fs.RenameAsync(_itemToRename.FullPath, NewName);
            _onSuccess();
            ShouldClose = true;
        }
        catch (Exception ex)
        {
            var error = $"Failed to rename: {ex.Message}";
            SetStatus(error);
            _onError(error);
        }
    }
    private void SetStatus(string message)
    {
        StatusMessage = message;
        HasStatusMessage = !string.IsNullOrEmpty(message);
    }
}

# AetherExplorer Plugins

Drop plugin folders under `Plugins/` next to the desktop executable.
Each folder should contain a DLL with the same name as the folder.

Example:

- `Plugins/ImageTools/ImageTools.dll`

Plugins implement `IFileExplorerPlugin` and can contribute:

- context menu actions
- preview handlers
- virtual file-system providers

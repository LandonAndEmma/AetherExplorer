# AetherExplorer

A modern, Linux file manager inspired by Windows File Explorer and Nautilus (GNOME Files). Built with AvaloniaUI for a polished experience.

## Features

- **Modern UI**: Dark theme with icons taken from your system
- **Tabbed Browsing**: Multiple tabs with Ctrl+T / Ctrl+W
- **Navigation Pane**: Quick access to bookmarks, drives, and system locations
- **File Operations**: Copy, move, delete, rename with progress tracking
- **Volume Management**: Mount, unmount, and eject external drives
- **Plugin System**: Extensible architecture with sample plugin included
- **Keyboard Shortcuts**: 
  - Ctrl+T: New tab
  - Ctrl+W: Close tab
  - Alt+Left/Right: Back/Forward
  - Alt+Up: Go to parent
  - Delete: Delete selected
  - Ctrl+F: Search

## Building

```bash
./build.sh Release
```

Output will be in `artifacts/linux-x64/`.

## Requirements

- Linux (x64)
- .NET 10 SDK

## Architecture

- **AetherExplorer.Core**: Models and interfaces
- **AetherExplorer.Infrastructure**: Services (file system, search, volumes)
- **AetherExplorer.UI**: Views and ViewModels (Avalonia)
- **AetherExplorer.Desktop**: Application entry point
- **AetherExplorer.Plugins**: Sample plugin demonstrating the API

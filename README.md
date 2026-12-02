# Lakerfield.Clipboard

A compact, always-on-top clipboard history for Windows. It remembers the last things you copied, lets you pin the ones you need more often, and puts them back on the clipboard (or pastes them straight into the active window) with a single click.

## Run without installing

```bash
dnx Lakerfield.Clipboard
```

The terminal is released immediately; the app keeps running in the corner of the screen and in the system tray.

## Installation

```bash
dotnet tool install --global Lakerfield.Clipboard
lakerfield-clipboard
```

## Usage

- **Copy** text anywhere: it appears at the top of the list. The last 25 items are kept.
- **Click** an item to put it back on the clipboard and paste it into the window you were working in. `Ctrl`+click only copies. The paste button in the header switches these two around.
- **Pin** an item (hover a row) to keep it at the top. Pins survive a restart; the regular history is kept in memory only and never written to disk.
- **Search** by typing in the search box; `Up`/`Down` select, `Enter` uses the selected item, `Esc` clears the search or returns to the previous window.
- **Ctrl+Alt+V** shows or hides the window from any application.
- **Drag** the header to move the window and drag the edges to resize it; position and size are remembered.
- The **tray icon** toggles the window; its menu clears the history and exits the app.

Content that password managers mark as excluded from clipboard history is ignored.

## Settings

Settings and pins are stored in `%AppData%\Lakerfield.Clipboard`. Edit `settings.json` while the app is not running:

| Setting       | Default      | Description                                              |
|---------------|--------------|----------------------------------------------------------|
| `HotKey`      | `Ctrl+Alt+V` | Global show/hide hotkey. An empty value disables it.     |
| `DirectPaste` | `true`       | Paste into the active window when an item is clicked.    |
| `MaxHistory`  | `25`         | Number of unpinned items to remember.                    |

## Command line

| Option        | Description                                                        |
|---------------|--------------------------------------------------------------------|
| `--no-detach` | Keep the app attached to the terminal it was started from.         |

## Requirements

- Windows 10 or 11 (x64 or ARM64)
- .NET 10 runtime

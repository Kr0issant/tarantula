# Client (`client/`)

Avalonia UI (.NET 9) desktop application using `CommunityToolkit.Mvvm`.

## Folder Structure
- `Models/` — `AppSettings`, `ClipboardItem`, `FileMetadata`, `DeviceInfo`, `PendingUploadFile`
- `Services/`:
  - `SignalRService.cs` — Manages `HubConnection`, reconnects, query-string `deviceId`/`deviceNickname`, and hub events.
  - `FileTransferService.cs` — HTTP client for `/tarantula/files` uploads, paged listing, and downloads.
  - `SettingsService.cs` — Persists `settings.json` in `%AppData%\Tarantula\settings.json` (Windows) or `~/.config/Tarantula/settings.json` (Linux).
- `ViewModels/` — `MainWindowViewModel`, `FeedViewModel`, `FilesViewModel`, `DevicesViewModel`, `SettingsViewModel`
- `Views/` — `MainWindow.axaml`, `FeedView.axaml`, `FilesView.axaml`, `DevicesView.axaml`, `SettingsView.axaml`

## Key Features
- **Feed**: Send text (`Enter` to send, `Shift+Enter` for newline), drag-and-drop or pick files to stage with per-file **Quickie** and **Keep Permanently** toggles, and copy received text or quickie files.
- **Files**: Filter by **All / Temporary / Permanent**, download files to `LocalPermanentFolder` (defaults to OS `Downloads`), or drag-and-drop files to stage them in Feed.
- **Devices**: Set device nickname, update Hub URL, and view connected devices.
- **Settings**: Configure Hub URL, auto-connect, separate `AutoSyncLocalClipboard` / `AutoSyncHubClipboard` toggles, `LocalTempFolder`, `LocalPermanentFolder`, and max quick files kept.

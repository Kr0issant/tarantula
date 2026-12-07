# Client (`client/`)

Avalonia UI (.NET 9) desktop application using `CommunityToolkit.Mvvm`.

## Folder Structure
- `Converters/` — `FileIconConverter` (maps file extensions to photo/video/archive/document icons)
- `Models/` — `AppSettings`, `ClipboardItem`, `FileMetadata`, `DeviceInfo`, `PendingUploadFile`, `TransferItem`
- `Services/`:
  - `SignalRService.cs` — Manages `HubConnection`, reconnects, query-string `deviceId`/`deviceNickname`, and hub events.
  - `FileTransferService.cs` — HTTP client for `/tarantula/files` uploads, paged listing, and streaming downloads with progress reporting.
  - `SettingsService.cs` — Persists `settings.json` in `%AppData%\Tarantula\settings.json` (Windows) or `~/.config/Tarantula/settings.json` (Linux).
  - `ToastService.cs` — In-app auto-dismissing toast notification queue.
  - `ShellHelper.cs` — Cross-platform helper to open containing folders.
- `ViewModels/` — `MainWindowViewModel`, `FeedViewModel`, `FilesViewModel`, `TransfersViewModel`, `DevicesViewModel`, `SettingsViewModel`
- `Views/` — `MainWindow.axaml`, `FeedView.axaml`, `FilesView.axaml`, `TransfersView.axaml`, `DevicesView.axaml`, `SettingsView.axaml`

## Key Features
- **Feed**: Send text (`Enter` to send, `Shift+Enter` for newline), expand/collapse long entries, drag-and-drop or pick files to stage with per-file **Quickie** and **Keep Permanently** toggles, copy received text/quickie files, and enforce `MaxZoneAFiles` local temp cleanup.
- **Files**: Filter by **All / Temporary / Permanent**, search by filename or sender, paginate, and download files to `LocalPermanentFolder` (defaults to OS `Downloads`).
- **Transfers**: Live upload/download history (excluding quickies) with progress bar, transferred bytes, speed (`MB/s`), ETA, **Cancel**, and **Open Folder**.
- **Devices**: Set device nickname, update Hub URL, view assigned `DeviceId`, and monitor connected devices.
- **Settings**: Configure Hub URL (with validation), auto-connect, minimize-to-tray on close, separate `AutoSyncLocalClipboard` / `AutoSyncHubClipboard` toggles, `LocalTempFolder`, `LocalPermanentFolder`, and max quick files kept.
- **Desktop Integration & Shortcuts**: System tray icon with **Open Tarantula / Connect / Quit**, `Ctrl+1`–`5` to switch tabs, and `Escape` to clear search or staged files.

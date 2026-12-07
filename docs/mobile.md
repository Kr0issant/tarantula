# Mobile (`mobile/`)

Avalonia.Android (.NET 10) app sharing `Tarantula.Core` with the desktop client.

## Structure
- `AndroidApplication.cs` — `AvaloniaAndroidApplication<App>` entry point.
- `MainActivity.cs` — `AvaloniaMainActivity` handling `OnResume` auto-reconnect and `OnWindowFocusChanged` foreground clipboard sync.
- `Services/`:
  - `AndroidPlatformService.cs` — Opens downloaded files via `FileProvider` + `Intent.ActionView`, and resolves the Android `Downloads/Tarantula` folder.
  - `TarantulaForegroundService.cs` — Optional foreground service keeping the SignalR connection alive in the background (with configurable notification channel importance).
- `Views/` — Mobile-tailored portrait views (`MainView`, `FeedView`, `FilesView`, `TransfersView`, `DevicesView`, `SettingsView`) with bottom tab navigation and **Paste & Send** support.

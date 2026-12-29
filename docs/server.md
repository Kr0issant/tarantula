# Server (`server/`)

ASP.NET Core application hosting the SignalR hub, HTTP file endpoints, and background cleanup.

## SignalR Hub (`TarantulaHub`)
- **Query parameters on connect**:
  - `deviceId` (optional) — Reconnects an existing device if valid; otherwise the server assigns a new one.
  - `deviceNickname` (optional) — Initial display name (defaults to `"Guest"`).
- **Server → Client events**:
  - `AssignedDeviceId(string deviceId)`
  - `ClipboardHistory(List<ClipboardEntry> entries)`
  - `ReceiveText(ClipboardEntry entry)`
  - `DevicesUpdated(List<DeviceInfo> devices)`
  - `ReceiveFileMetadata(FileMetadata metadata)`
- **Client → Server methods**:
  - `SetNickname(string name)`
  - `SyncText(string text)`

## HTTP File Endpoints (`/tarantula/files`)
- `POST /tarantula/files/` — Multipart form upload (`file`, `isPermanent`, `isQuickie`, `senderNickname`). Broadcasts `ReceiveFileMetadata` to all connected clients.
- `GET /tarantula/files/?page=1&pageSize=20` — Returns paged file metadata (`Page`, `PageSize`, `TotalCount`, `Items`).
- `GET /tarantula/files/{id:guid}` — Streams file content with range processing enabled.

## Configuration & Updates (`ServerConfig`, `UpdateService`)
- Loads or creates `server-config.json` (`~/.config/Tarantula/server-config.json` on Linux, `%AppData%\Tarantula\server-config.json` on Windows, or `--config <path>` / `TARANTULA_CONFIG`).
- Defaults `ListenUrl` to `http://0.0.0.0:5168` unless `ASPNETCORE_URLS` or `--urls` is set.
- `GET /tarantula/version` exposes current version and latest update check status.
- Supports `--version`, `--check-update`, `--update`, and optional periodic background update checks / auto-updates via `UpdateCheckBackgroundService`.

## Background Cleanup (`CleanupService`)
- Periodically evicts temporary files using LRU when total temp storage exceeds `ServerConfig.MAX_TEMP_STORAGE_BYTES`.
- Removes expired disconnected devices based on `ServerConfig.DEVICE_TIMEOUT_MINUTES`.

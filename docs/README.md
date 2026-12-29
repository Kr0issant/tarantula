# Tarantula Documentation

Tarantula is a cross-platform local/LAN/Tailscale clipboard and file-sharing app built with **ASP.NET Core + SignalR** (server) and **Avalonia UI** (desktop client).

## Contents
- [Server Architecture & API](server.md)
- [Client Architecture & UI](client.md)
- [Mobile Architecture & Android](mobile.md)
- [CI/CD & Releases](cicd.md)

## High-Level Flow
1. **Control & Real-Time Events (SignalR)** — Device registration, nicknames, text clipboard history, and file metadata broadcasts go over `TarantulaHub`.
2. **File Bytes (HTTP)** — File uploads and downloads stream over `/tarantula/files` so large payloads don't block SignalR.
3. **Quickie vs. Temporary vs. Permanent Files**:
   - **Quickie** (`IsQuickie = true`, ≤ 10 MB, non-permanent): Auto-downloaded by clients to `LocalTempFolder` (`%LocalAppData%\Temp\tarantula` on Windows, `/tmp/tarantula` on Linux).
   - **Temporary**: Stored on the server in temp storage and subject to LRU cleanup.
   - **Permanent**: Stored in `Downloads/tarantula` on the server and ignored by LRU cleanup.

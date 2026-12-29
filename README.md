# Tarantula 🕷️

[![CI](https://github.com/Kr0issant/tarantula/actions/workflows/ci.yml/badge.svg)](https://github.com/Kr0issant/tarantula/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/Kr0issant/tarantula?include_prereleases)](https://github.com/Kr0issant/tarantula/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-teal.svg)](LICENSE)

A self-hosted clipboard and file-sharing tool for your devices over LAN or Tailscale.

One machine runs the hub server, and your other devices connect to it to share text snippets, quick files, and larger temporary or permanent files without relying on third-party cloud storage.

---

## How to Use

### Text & Quickies (Feed Tab)
- Send text snippets to all connected devices (`Shift+Enter` for a new line).
- Drag and drop files onto the **Feed** or **Files** tab (or use **Pick File**) to stage them for upload.
- Per-file storage options before uploading:
  - **Quickie** (default for files ≤ 10 MB): Auto-downloaded by connected clients to their local temp folder.
  - **Temporary** (neither checked): Listed in **Files** for on-demand download; subject to server LRU cleanup.
  - **Keep Permanently**: Excluded from automatic server cleanup.

### Files Tab
- Filter between **All**, **Temporary**, and **Permanent** files.
- Click **Download** to save any file to your `Local Permanent Folder` (defaults to `Downloads`).

### Automatic Clipboard Sync (Settings Tab)
- **Auto-send local clipboard copies to hub**: Syncs new text you copy on this device to the hub.
- **Auto-copy incoming hub entries to local clipboard**: Places incoming text and Quickie files onto your clipboard so `Ctrl+V` pastes them directly.

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

---

## Setup

### 1. Start the Server

Run this on the machine acting as your hub (listens on port `5168` by default):

```bash
cd server
dotnet run
```

### 2. Start the Client

Run this on each desktop device:

```bash
cd client
dotnet run
```

### 3. Connect

1. In **Devices** or **Settings**, enter the hub's base URL (e.g., `http://127.0.0.1:5168` or `http://100.x.x.x:5168`).
2. Set a **Nickname** in **Devices** and click **Save**.
3. Click **Connect**.

---

## Documentation

For technical details on the server endpoints, SignalR events, client/mobile structure, and CI/CD, see [docs/README.md](docs/README.md).

## Contributing & License

See [CONTRIBUTING.md](CONTRIBUTING.md) for branching (`main` / `dev`), commit conventions, and PR guidelines. Licensed under the [MIT License](LICENSE).

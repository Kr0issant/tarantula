# Tarantula

A self-hosted clipboard and file-sharing tool for your devices over LAN or Tailscale.

---

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)

---

## Setup

### 1. Start the Server

Run this on the machine that will act as your hub:

```bash
cd server
dotnet run
```

By default, the server listens on port `5168`. Make sure the machine's IP (e.g., your Tailscale IP or LAN IP) is reachable from your other devices.

### 2. Start the Client

Run this on each desktop device you want to connect:

```bash
cd client
dotnet run
```

### 3. Connect to the Hub

1. Open the **Devices** (or **Settings**) tab.
2. Enter your hub's URL (for example: `http://100.x.x.x:5168/test`).
3. Set a **Nickname** for this device and click **Save**.
4. Click **Connect** in the top bar (or in **Devices**).

---

## How to Use

### Sharing Text (Feed Tab)
- Type or paste text into the input box and press **Enter** (or click **Send Text**). Use **Shift+Enter** for a new line.
- Click **Copy** on any entry in the history list to copy it to your clipboard.

### Sharing Files (Feed & Files Tabs)
- **Stage files**: Drag and drop files onto the **Feed** or **Files** tab, or click **Pick File**.
- **Choose how each file is stored**:
  - **Quickie** (checked by default for files ≤ 10 MB): Automatically downloaded by connected clients to their temp folder.
  - **Temporary** (uncheck both): Uploaded to the server's temp storage and listed in the **Files** tab for manual download. Subject to automatic server cleanup.
  - **Keep Permanently**: Stored in the server's permanent folder (`Downloads/tarantula`) and ignored by automatic cleanup.
- Click **Upload Staged Files** to send them.
- On the **Files** tab, filter by **All / Temporary / Permanent** and click **Download** to save a file to your configured `Local Permanent Folder` (defaults to your `Downloads` folder).

### Automatic Clipboard Sync (Settings Tab)
- **Auto-send local clipboard copies to hub**: Automatically sends new text you copy on this device to the hub.
- **Auto-copy incoming hub entries to local clipboard**: Automatically places incoming text and Quickie files onto your device's clipboard so you can paste them with `Ctrl+V`.

---

## Documentation

For technical details on the server endpoints, SignalR events, and client structure, see [docs/README.md](docs/README.md).

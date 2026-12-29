# CI/CD & Releases

Tarantula uses GitHub Actions for continuous integration, unit testing, and multi-platform release builds.

## Workflows

### 1. Continuous Integration (`.github/workflows/ci.yml`)
Runs on pushes and pull requests to `main`:
- Restores, builds (`Release`), and runs xUnit tests across `tarantula.slnx` (`server`, `core`, `client`, `tests`).
- Installs the `.NET 10` Android workload and verifies `mobile/mobile.csproj` builds cleanly.

### 2. Release Publishing (`.github/workflows/release.yml`)
Triggered by pushing a semantic version tag (`v*.*.*`) or manually via **Actions → Release → Run workflow**:

```bash
git tag v0.2.0
git push origin v0.2.0
```

Produces a GitHub Release with `SHA256SUMS.txt` and the following binaries:
- `tarantula-server-linux-x64.tar.gz`
- `tarantula-server-linux-arm64.tar.gz`
- `tarantula-server-win-x64.exe`
- `tarantula-client-win-x64.exe`
- `tarantula-client-linux-x64.tar.gz`
- `tarantula-android.apk`

## Android Release Signing (Optional)
To keep the same signing key across APK upgrades (so Android updates in-place without uninstalling), generate a keystore once and add these repository secrets under **Settings → Secrets and variables → Actions**:
- `ANDROID_KEYSTORE_BASE64`: Base64-encoded `.keystore` file
- `ANDROID_KEYSTORE_PASS`: Keystore password
- `ANDROID_KEY_ALIAS`: Key alias
- `ANDROID_KEY_PASS`: Key password

If these secrets are not set, the workflow falls back to default Android debug signing.

## Server Auto-Update & CLI
The published server binary reads/creates `server-config.json` in `%AppData%\Tarantula\` (Windows) or `~/.config/Tarantula/` (Linux) — override with `--config <path>` or `TARANTULA_CONFIG`.

Key update settings in `server-config.json`:
```json
{
  "ListenUrl": "http://0.0.0.0:5168",
  "GitHubRepo": "Kr0issant/tarantula",
  "CheckForUpdates": true,
  "AutoUpdate": false,
  "UpdateCheckIntervalMinutes": 360
}
```

- When `AutoUpdate` is `true` and the server is managed by `systemd` (`Restart=always`), it downloads the new release binary, atomically replaces itself, and exits so `systemd` starts the updated version.
- CLI flags:
  - `./server --version` — print current version
  - `./server --check-update` — check GitHub Releases once
  - `./server --update` — download and apply the latest release
  - `./server --config /path/to/server-config.json` — use a custom config file

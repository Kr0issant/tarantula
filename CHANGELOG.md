# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.1] - 2026-12-30

### Security
- Updated `Microsoft.AspNetCore.SignalR.Client` to `10.0.16` in `Tarantula.Core`, resolving `NU1903` high-severity advisories in transitive `System.Text.Json 11.0.0`.
- Enforced SHA-256 verification against `SHA256SUMS.txt` in `UpdateService.ApplyUpdateAsync` before replacing the server binary, with Windows backup rollback on failed moves.
- Added strict filename sanitization and directory containment checks in server `FileStorageService`, client `FileTransferService.DownloadFileAsync`, and Android share/picker cache helpers, including protecting `permanent-index.json` from upload overwrite.
- Hardened `.github/workflows/release.yml` by passing `workflow_dispatch` tag inputs via `env` and staging the Android signing keystore in `$RUNNER_TEMP`.

### Fixed
- Fixed `ServerDeviceInfo` DTO mismatch so connected devices and `IsSelf` render accurately in `DevicesViewModel`.
- Passed `connectionId` on file uploads to prevent Quickie self-download and clipboard overwrite on the uploading device, while updating local `Files` and `Feed` views immediately.
- Hardened `FileStorageService` with `.part` staging + atomic rename, serialized filename replacement, startup cleanup of stale temp files, persisted `UploadedAt` timestamps, and `FileNotFoundException` handling in `OpenRead`.
- Synchronized `DeviceInfo` / `DeviceRegistry` mutations so stale disconnects cannot overwrite newly reconnected connections or race with expiry cleanup.
- Guarded `CleanupService` and `UpdateCheckBackgroundService` timer loops against transient exceptions and fixed prerelease vs. stable semver comparison in `UpdateService.IsNewerVersion`.
- Streamed client downloads via `.part` files with atomic rename, preserved reverse-proxy URL prefixes in `FileTransferService.GetBaseUrl`, validated Hub URLs in `DevicesViewModel`, returned `Task<bool>` from `SignalRService.SendTextAsync`, guarded connect/disconnect concurrency, disposed `TransferItem` cancellation sources, and deduplicated replaced filenames in `FilesViewModel`.
- Prevented duplicate clipboard event subscriptions on desktop tray restore and mobile view re-attach, added clipboard polling re-entrancy guards, suppressed clipboard echo loops on Feed copy, disconnected SignalR on desktop exit, fixed `ShellHelper.OpenFolder` argument handling on Linux/macOS, moved Android share URI copying off the UI thread, and guarded `AndroidPlatformService.OpenFolder` against directories.
- Updated `docs/client.md` and `docs/server.md` and expanded the unit test suites (`40` passing tests).

## [0.1.0] - 2026-12-08

### Added
- ASP.NET Core + SignalR hub server (`TarantulaHub`) with device registry, clipboard history, HTTP file endpoints (`/tarantula/files`), and LRU temp cleanup.
- Shared `Tarantula.Core` library for models, services, ViewModels, and converters.
- Cross-platform Avalonia desktop client (`client/`) with Feed, Files, Transfers, Devices, Settings, system tray support, and drag-and-drop uploads.
- Avalonia Android mobile app (`mobile/`) with bottom navigation, foreground sync service, FileProvider opening, and Android Share Sheet (`ACTION_SEND`) support.
- Server JSON config persistence (`server-config.json`), CLI flags (`--version`, `--check-update`, `--update`, `--config`), and optional GitHub Releases auto-updater.
- Root solution (`tarantula.slnx`), centralized versioning (`Directory.Build.props`), and xUnit test suites for `server` and `core`.
- GitHub Actions CI and multi-platform Release workflows (Linux/Windows server, Windows/Linux desktop client, Android APK).
- Repository standards: MIT license, contributing guide, code of conduct, security policy, `.editorconfig`, and GitHub issue/PR templates.

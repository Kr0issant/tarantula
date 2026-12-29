# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- Server JSON config persistence (`server-config.json`), CLI flags (`--version`, `--check-update`, `--update`, `--config`), and optional GitHub Releases auto-updater.
- Root solution (`tarantula.slnx`), centralized versioning (`Directory.Build.props`), and xUnit test suites for `server` and `core`.
- GitHub Actions CI and multi-platform Release workflows (Linux/Windows server, Windows/Linux desktop client, Android APK).
- Repository standards: MIT license, contributing guide, code of conduct, security policy, `.editorconfig`, and GitHub issue/PR templates.

## [0.1.0] - 2026-12-08

### Added
- ASP.NET Core + SignalR hub server (`TarantulaHub`) with device registry, clipboard history, HTTP file endpoints (`/tarantula/files`), and LRU temp cleanup.
- Shared `Tarantula.Core` library for models, services, ViewModels, and converters.
- Cross-platform Avalonia desktop client (`client/`) with Feed, Files, Transfers, Devices, Settings, system tray support, and drag-and-drop uploads.
- Avalonia Android mobile app (`mobile/`) with bottom navigation, foreground sync service, FileProvider opening, and Android Share Sheet (`ACTION_SEND`) support.

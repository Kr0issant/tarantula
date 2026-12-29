# Security Policy

## Supported Versions

Only the latest release on `main` receives security updates.

## Threat Model Note

Tarantula is designed for **private networks** (LAN or encrypted mesh VPNs such as Tailscale). It does not include built-in user authentication or TLS termination by default — do not expose the Tarantula server directly to the public internet without a reverse proxy and authentication layer.

## Reporting a Vulnerability

If you discover a security vulnerability, please **do not** open a public issue. Instead:

1. Use [GitHub Security Advisories](https://github.com/Kr0issant/tarantula/security/advisories/new) to report the issue privately.
2. Include a clear description, steps to reproduce, and affected component (`server`, `client`, `mobile`, or `core`).

You can expect an initial response within a few days.

# Contributing to Tarantula

Thanks for your interest in contributing to Tarantula. Please follow the conventions below to keep the codebase, commit history, and releases clean.

---

## Branching Strategy

| Branch | Purpose |
|---|---|
| `main` | Stable, release-ready code. Updated by merging `dev` when cutting a release. |
| `dev` | Active integration branch for day-to-day features, fixes, and improvements. |
| `feat/<name>` | New features (branched from `dev`, merged back into `dev`). |
| `fix/<name>` | Bug fixes (branched from `dev`, or from `main` for urgent hotfixes). |
| `docs/<name>` | Documentation-only updates. |
| `chore/<name>` | CI/CD, dependency updates, refactoring, and maintenance. |

### Release Flow
1. Merge tested changes into `dev`.
2. Open a PR from `dev` into `main` once ready for a release, updating `CHANGELOG.md` and `Directory.Build.props` if needed.
3. After merging to `main`, create and push a semantic version tag (`vX.Y.Z`):
   ```bash
   git checkout main && git pull
   git tag v0.2.0
   git push origin v0.2.0
   ```
   Pushing a `v*.*.*` tag automatically triggers `.github/workflows/release.yml` to build and publish all platform binaries.

---

## Commit Conventions

Use [Conventional Commits](https://www.conventionalcommits.org/):

```text
<type>(<scope>): <short imperative summary>
```

- **Types**: `feat`, `fix`, `docs`, `refactor`, `test`, `ci`, `chore`
- **Scopes** (optional): `server`, `core`, `client`, `mobile`, `docs`, `ci`
- **Examples**:
  - `feat(mobile): support multiple file sharing via ACTION_SEND_MULTIPLE`
  - `fix(server): handle duplicate filenames during concurrent uploads`
  - `test(core): add unit tests for HubUrl normalization`

Keep commits logical and self-contained. Avoid bundling unrelated changes into a single commit.

---

## Code Style & Architecture

- Follow `.editorconfig` (4 spaces for C#, 2 spaces for AXAML/XML/YAML/JSON, file-scoped namespaces).
- **Naming**:
  - `PascalCase` for types, methods, properties, and events.
  - `_camelCase` for private fields; `camelCase` for local variables and parameters.
  - `I`-prefixed interfaces (`IPlatformService`).
- **Project Boundaries**:
  - Keep `core/` platform-agnostic (no Windows/Linux/Android-specific APIs). Put platform-specific implementations in `client/` or `mobile/` behind interfaces in `core/Services/`.
  - Keep `server/` independent of UI packages (`Avalonia`, `CommunityToolkit.Mvvm`).
- Never commit secrets, `.keystore`/`.jks` files, or machine-specific absolute paths.

---

## Local Verification

Before opening a pull request, verify that the solution builds and tests pass:

```bash
dotnet test tarantula.slnx -c Release
```

If you modified `mobile/` or `core/`, also verify the Android build (requires the `android` workload):

```bash
dotnet build mobile/mobile.csproj -c Release -f net10.0-android
```

---

## Pull Requests

- Target **`dev`** by default (only release PRs and hotfixes target `main`).
- Fill out the PR template completely, including how you tested your changes.
- Include screenshots or screen recordings for UI changes in `client/` or `mobile/`.
- Ensure all CI checks pass before requesting review.

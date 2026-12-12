# Publication retry verification, 2026-12-12

Candidate: **0.1.0-beta.2**, Windows x64. This is a preview and not Store approval.

## Changes

- Pin the official plugin CLI and the Macro Deck SDK family to stable **3.1.2**.
- Add a repository-local tool manifest for reproducible CLI restore.
- Explicitly include the third-party notices in the package recipe.
- Retain native per-platform builds, repository tests and stub-host conformance in the official release workflow.
- Include the previously tested named layouts and placement lock.

The upstream single-platform handoff fix is merged in [GitHub-Actions PR 10](https://github.com/Macro-Deck-App/GitHub-Actions/pull/10) and present in `@v1`. Our [PR 6](https://github.com/Macro-Deck-App/GitHub-Actions/pull/6) was closed in favor of that implementation.

## Local checks

Environment: Windows 11 x64, .NET SDK 10.0.404, Macro Deck 3.1.0.

- Release build: zero warnings and errors.
- NUnit: 6 passed, 0 failed.
- Layout model tests: 5 passed, 0 failed.
- Publication validation: zero warnings and errors.
- Conformance suite 1.3.0: 33 passed, 0 failed, 17 skipped; MDC0201 passed.
- NuGet vulnerability queries covered both the solution and the separately published Windows companion; no known vulnerable packages were reported.
- Dependency policy was checked against all three resolved project graphs: 42 distinct package/version pairs; no disallowed MacroDeck packages.
- Packaging completed without missing-file warnings after adding `include: ["Notices"]`.

Local artifact SHA-256:

`392CEAF26B14193F90FE8F843A48903E56EA3A2A94BA4D9D04251BF314ECD984`

The companion was extracted from these exact package bytes and launched with the existing private development web-client profile. The developer verified real transparency, the retained authenticated session and widgets, countdown start/pause, the saved-layout menu, placement lock/unlock and closing the owned window. The account holder additionally confirmed smooth touch movement/resizing, countdown interaction, dragging File Explorer through empty areas, loading a saved layout and placement lock/unlock on this candidate.

These are local artifact and development-profile tests. A portal-produced signed installation, update/uninstall behavior and final Store submission remain separate checks. No new signed installation or Store approval is claimed.

## Six Store gates

| Gate | Evidence / remaining work |
| --- | --- |
| Creator guidelines | Current response read on 2026-12-12; `x-creator-guidelines-version: 7`. Representative public screenshots and final signed installation checks remain pending. |
| Blocked dependencies | Current public list empty; full resolved graphs reviewed. |
| Minimum SDK / CLI | SDK and CLI 3.1.2 meet both published minimums of 3.0.0. |
| Allowed MacroDeck packages | Every MacroDeck package in the resolved graphs is on the current allowed list. |
| Publisher / license / repository | MurciaSindicatoLibre, MIT and the public package repository match the existing connected project identity. Recheck the portal connection before triggering upload. |
| Required conformance | Applicable Required checks pass locally for win-x64, including MDC0201. The new GitHub workflow and its upload are not yet verified by these local results. |

## Reversal and data

The update does not replace the daily standalone Tauri executable or alter the original Macro Deck installation. Existing deck contents, saved layouts and web-client authentication remain private and are not part of the repository or release.

The previous GitHub preview is `v0.1.0-beta.1`. To reverse the build-tool changes in source, revert the publication-update commit; the prior local CLI remains separately available. Do not copy a Store installation's credentials into a development session or delete another client's WebView2 profile.

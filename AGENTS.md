# Project guidance

Desktop Overlay is a Windows x64 Macro Deck 3 plugin. The project under `src/DesktopOverlay` registers one widget type and Show, Close and Toggle actions. The owned Win32 WebView2 window lives under `src/DesktopOverlay/Window` and runs in a separate process using the same assembly and dotnet host. The native background uses WS_EX_NOREDIRECTIONBITMAP and direct WebView2 rendering. Do not switch to composition hosting without repeating touch performance tests.

## Identity and data

- Public package id: `io.github.murciasindicatolibre.desktop-overlay`. Keep it stable after first publication. The old `local.desktop-overlay` prototype is separate.
- Publisher: MurciaSindicatoLibre. License: MIT. Preserve all third party notices.
- Only write user data under `MACRO_DECK_PLUGIN_DATA_DIRECTORY`. Never write next to the signed executable or commit profiles, credentials, compiled companions or personal screenshots.
- Retain normal web-client authentication. A host credential must not become a web-client token.
- Stop only the owned companion, never the original Macro Deck server or an unrelated panel.

## SDK and implementation

- Keep `Program.cs` as the official builder, logging, localization and integration registration flow. Extra services are registered before Build.
- Widget/action ids in SDK calls are local ids. Let the host qualify them.
- Keep constructors free of side effects, initialization idempotent and concurrent actions synchronized.
- Forward cancellation tokens, report truthful ActionResult failures and dispose sessions and child-process resources.
- All user-facing plugin text belongs in Localization/Strings.resx and its translations. Companion text belongs in Localization/Labels.resx and its translations.
- Do not set a listener URL or add endpoints under /_macrodeck/.
- Keep analyzers, nullable checking and build warning-free. C# uses tabs. Comments explain constraints in English. Do not add attribution trailers to commits.

## Verification and Store gate

Work on a feature or fix branch. Use Windows and the pinned SDK. Run build, tests and official artifact conformance after capability, manifest or cancellation changes. The release workflow must keep `build-per-platform: true`, tests and the stub-host conformance enabled because the companion uses Windows desktop APIs.

Fetch these current documents before changes and again before declaring completion; if a fetch fails, report it instead of assuming their contents:

- https://api.macro-deck.app/api/v1/public/creator-guidelines
- https://api.macro-deck.app/api/v1/public/dependency-policy/blocked-packages
- https://api.macro-deck.app/api/v1/public/dependency-policy/sdk

Check the six release gates: creator guidelines, blocked packages in the full dependency graph, minimum SDK, allowed MacroDeck packages, matching publisher/license/repository metadata, and passing Required conformance checks for every declared platform including MDC0201. Record the guidelines response version and any unfinished gate. A public repository is not Store approval.

Before release, install and test the exact intended build and repeat the manual checks in docs/TESTING.md. Never represent a development pairing as a signed Store installation. Publishing a GitHub release starts the official portal-upload workflow; do that only when the repository is connected to the intended Creator Portal project.

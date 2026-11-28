# Testing

The prototype was exercised on Windows 11 x64 with Macro Deck 3.0.5 and a 1080 × 1920 portrait touchscreen. The widget was registered through the official local pairing flow, appeared in the normal widget picker, and opened the companion. Web-client sign-in was completed by the account holder.

The developer exercised the widget picker, preview, action launch and countdown mouse interaction. The account holder supplemented these checks with real touch tests: group movement, scaling, countdown start/pause, and dragging File Explorer through an empty area while widgets stayed above it. A direct-rendering implementation replaced a capture-based control after stutter was reproduced. The account holder confirmed smooth movement and functioning input pass-through after the change.

The automated suite covers registration and default-action wiring, a side-effect-free picker preview, declining another provider's widget, cancellation and idempotent close, English/Spanish resources, and starting one real companion process followed by shutdown.

Before a Store release, run publication validation and conformance on the final artifact and install that exact build for manual checks. Do not claim a signed Store installation test for a self-registering development session.

## Manual release checks

1. Add the widget from the picker; opening its preview must not start a companion.
2. Press it to open one overlay. Repeat Show: there must still be only one.
3. Complete the web-client authentication flow, then test representative widgets.
4. Move and resize to all screen edges using both mouse and touch. The controls and widgets must remain recoverable.
5. Verify hover/touch control reveal and hiding.
6. Click and drag File Explorer through empty areas. Widgets must remain visible above normal windows.
7. Close and reopen, confirming saved sign-in and placement.
8. Stop the plugin and confirm no owned companion remains. Repeat startup/shutdown and check unexpected parent termination.
9. Test connection failure and retry, installation, uninstall, update and data retention using the final build.
10. Repeat affected tests after Macro Deck, WebView2 or plugin dependency changes.

System Media, CPU/RAM indicators and countdown were exercised. A standalone YouTube Music integration has not been validated. Do not advertise that additional integration as tested.

## Publication preparation — 2026-11-28

The Windows x64 `0.1.0-beta.1` candidate built without warnings, passed all six automated tests, and passed publication validation with no errors or warnings. Official conformance suite 1.3.0 reported 33 passed, 0 failed and 17 skipped; MDC0201 passed. Skips concern capabilities or scenarios the suite does not exercise for this artifact.

Candidate SHA-256: `A721B19760CD3F80364D84CF909AEB3DE769FD835BD3D9441CECDC9A93EEA835`.

The six Store gates were checked against the public policy endpoints on that date:

| Gate | Result |
| --- | --- |
| Creator guidelines | Version 7 reviewed. Portal listing, applicable imagery/badge and final installation/update/error-path testing remain pending. |
| Blocked dependencies | Passed for the resolved plugin, tests and companion dependency graphs; the current blocked-package list is empty. |
| Minimum SDK/CLI | Passed: SDK 3.0.0 and CLI 3.1.0-beta.4 meet the published minimums of 3.0.0. |
| Allowed MacroDeck packages | Passed for the resolved graphs. |
| Publisher/license/repository | Public repository and MIT license confirmed. Matching the Creator Portal owner is pending account/project setup. |
| Required conformance | Applicable checks passed for the sole declared platform, win-x64, including MDC0201. |

This is a locally built candidate, not a signed Store installation. No Store submission or approval is claimed. Recheck policies and test the exact portal build before submitting it for review.

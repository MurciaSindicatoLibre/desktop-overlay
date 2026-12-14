# Testing

For the current SDK/CLI 3.1.2 publication retry and the exact local candidate checks, see [Verification, 2026-12-12](VERIFICATION-20261212.md). The historical reports below retain their original environment, versions and artifact hashes.

The prototype was exercised on Windows 11 x64 with Macro Deck 3.0.5 and a 1080 × 1920 portrait touchscreen. The widget was registered through the official local pairing flow, appeared in the normal widget picker, and opened the companion. Web-client sign-in was completed by the account holder.

The developer exercised the widget picker, preview, action launch and countdown mouse interaction. The account holder supplemented these checks with real touch tests: group movement, scaling, countdown start/pause, and dragging File Explorer through an empty area while widgets stayed above it. A direct-rendering implementation replaced a capture-based control after stutter was reproduced. The account holder confirmed smooth movement and functioning input pass-through after the change.

The automated suite covers registration and default-action wiring, a side-effect-free picker preview, declining another provider's widget, cancellation and idempotent close, English/Spanish resources, and starting one real companion process followed by shutdown.

The Win32 touch regression test loads a fixture in the actual WebView2 controller. It sends Chromium touch input to reveal controls, activate a widget, drag the panel and resize it. It also checks that the Windows window region covers a widget and leaves a gap after gesture release. This test uses a fixture profile and does not exercise a physical touchscreen.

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
11. Save two layouts with different positions and scales; load each and reopen the panel. Confirm names, placement and lock survive reopening.
12. Lock placement, attempt a drag and resize, and operate a normal widget. Verify the layouts menu remains reachable and unlock restores editing.
13. Update and delete a layout with the two-step confirmation, including keyboard use. Check that the menu remains usable and input passes through empty areas again after closing it.

The standalone `node --test tests/panel-layouts.test.cjs` suite covers profile persistence, adaptation to changed viewport dimensions, corrupt data and duplicate names, failed writes without state loss, and targeted update/removal while locked. It uses Node's built-in runner and no additional packages.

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

## Layouts and lock candidate, 2026-11-28

The local `0.1.0-beta.2` candidate adds named group placements and a placement lock. Release build and all six .NET tests passed; the five layout-model tests passed. Publication validation reported zero errors and zero warnings. Official conformance suite 1.3.0 reported 33 passed, 0 failed and 17 skipped, including a passing MDC0201 for win-x64.

Candidate SHA-256: `48B770D566F543A12CE205EAC892F9FB0A65F46F8F697758B059853C35204BC5`.

Native Windows checks using mouse and keyboard covered saving two placements with different positions and scales, loading the original placement, locking movement and resizing, and starting and pausing the countdown while locked. The paired development widget opened the updated companion with its existing authenticated profile; both saved layouts and the lock survived reopening. The panel was left unlocked.

The same scripts were built into the existing Tauri desktop client. Its session and previous placement survived the executable update. Saving a placement, confirming an update by keyboard, reopening, and checking the saved placement and lock passed.

The account holder subsequently confirmed the following touchscreen checks on that installed Tauri client: opening the layouts menu and saving a layout; moving and resizing the group and recovering both from the saved layout; blocking movement while keeping countdown start/pause functional; unlocking and moving again; dragging File Explorer through an empty area while widgets stayed above it; and closing/reopening the panel with the saved layout still available and recoverable. On 2026-11-30 the account holder also confirmed deleting the test layout through the two-step UI confirmation while preserving the other saved layout. These checks supplement the developer's mouse/keyboard checks. They do not establish a signed Store installation test or a separate touch test of the public plugin artifact. Targeted removal is also covered by the model tests.

Policies were fetched again after the changes. No dependency or permission changes were introduced.

| Gate | Result |
| --- | --- |
| Creator guidelines | Version 7 reviewed. Representative public screenshots and exact Store installation/update/error-path tests remain pending. |
| Blocked dependencies | Passed for the full resolved plugin, test and companion graphs (42 distinct packages); the current blocked list is empty. |
| Minimum SDK/CLI | Passed: SDK 3.0.0 and CLI 3.1.0-beta.4 satisfy the published minimums of 3.0.0. |
| Allowed MacroDeck packages | Passed for all resolved graphs. |
| Publisher/license/repository | MurciaSindicatoLibre, MIT and the connected public repository match the manifest and Creator Portal project. |
| Required conformance | Applicable checks passed for win-x64, including MDC0201. Unsupported capability checks were skipped. |

This candidate has not been published as a GitHub release or installed as a signed Store package. The first Store upload is still blocked by the official workflow's single-artifact merge failure, tracked in [GitHub-Actions issue 5](https://github.com/Macro-Deck-App/GitHub-Actions/issues/5). No Store approval is claimed.

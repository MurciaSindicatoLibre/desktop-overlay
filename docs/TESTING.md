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

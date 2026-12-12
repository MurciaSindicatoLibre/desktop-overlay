# Privacy and process lifetime

Desktop Overlay has no custom telemetry and no AI service at runtime. It loads the web client from the user's own Macro Deck server at `http://127.0.0.1:8193/`. The client and its widgets may make the network requests required by their own functionality. WebView2 retains Microsoft's runtime and update behaviour.

The WebView2 profile is stored under the private directory supplied by Macro Deck: `MACRO_DECK_PLUGIN_DATA_DIRECTORY/overlay/webview-profile`. It contains the web-client session, current panel placement, named layouts and placement lock setting. The new layout record stores only user-chosen names and group geometry. It is not stored in the signed installation version directory, committed to Git or uploaded with builds.

The plugin's host credential is not used as a web-client login. The user signs in or pairs the web client normally. Environment variables beginning with `MACRO_DECK_PLUGIN_` are removed from the child process environment; only the profile path is passed to the companion. Downloads, additional permission requests and popup windows are denied, and main navigation is restricted to the local server and the companion's own connection-error page.

Stopping the plugin closes the companion through an owned pipe. If graceful shutdown times out, only that owned process and its children may be terminated. The companion also exits when the pipe closes unexpectedly. The plugin does not stop the original Macro Deck server.

Do not include profiles, passwords, pairing codes or credential files when reporting a problem. If a screenshot would show personal widgets, media, messages or files, replace those with non-sensitive examples first.

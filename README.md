# Desktop Overlay for Macro Deck

A Windows desktop overlay that displays your existing Macro Deck web client with a transparent background. The plugin adds a **Transparent panel** widget to Macro Deck's normal widget picker, plus Show, Close and Toggle actions.

**Preview:** source code is public; the plugin is not available in the Macro Deck Store yet. The Store listing and first reviewed build are being prepared. This is an independent community plugin maintained by MurciaSindicatoLibre.

<a href="https://macro-deck.app/store/io.github.murciasindicatolibre.desktop-overlay"><img alt="Open in the Macro Deck Store" src="https://assets.macro-deck.app/branding/Open%20in%20the%20Macro%20Deck%20Store%20Badge%20Dark.png" height="56"></a>

The Store link becomes available after the first version is approved and published.

[Spanish usage guide](docs/USO-ES.md) · [Testing](docs/TESTING.md) · [Privacy](docs/PRIVACY.md) · [Third party notices](THIRD-PARTY.md)

## What it does

- Real transparent background, borderless window and always-on-top panel.
- Move and resize the widgets together, within the monitor's working area.
- Pass mouse and touch input through the empty areas to windows underneath, including dragging File Explorer by its title bar.
- Reveal panel controls by hovering over the widgets. Touching a widget reveals the controls temporarily.
- Keep the normal Macro Deck web-client authentication, widgets and settings.
- Close the owned overlay process when the plugin stops.
- English and Spanish interface.
- Save up to 20 named layouts with the panel's position and scale. Load, update or delete them from the layouts control.
- Lock dragging and resizing while keeping widgets active. Deliberately loading a saved layout remains available.

## Requirements and limits

- Windows 11 x64, Macro Deck 3 (tested with 3.0.5 and 3.1.0) and Microsoft Edge WebView2 Runtime.
- Macro Deck's web client must be available at **http://127.0.0.1:8193/**. This preview does not support a different host or port.
- The overlay opens on the Windows computer running the plugin. Pressing its widget from another device does not create a transparent window on that device.
- The plugin prefers a 1080 × 1920 portrait monitor, then any portrait monitor, then the first available monitor. There is no monitor picker yet.
- Widgets move as a group; their individual layout is edited in Macro Deck.
- Empty-area pass-through is temporarily suspended during a panel drag and while the web client shows a dialog. It is restored afterwards.
- No automatic startup, shortcut replacement or modification of the original Macro Deck installation.
- No guarantee of appearing over the Windows secure desktop, exclusive fullscreen apps or every elevated window.
- The presentation adaptation depends on the web client's structure. It has been exercised with Macro Deck 3.0.5 and 3.1.0; later versions require compatibility testing.

## Using the widget

Once a reviewed Store build is available:

1. Install Desktop Overlay from the Store.
2. Add **Transparent panel** from the normal widget picker.
3. Leave deck editing mode and press the widget to open the overlay.
4. Sign in or pair the web client in the new window. Never post your password or pairing code in an issue.
5. Use the Move and Resize controls. Press the widget again to close the overlay.
6. Open **▦ Layouts and placement** to save the current placement with a name, load a saved layout or lock placement. Updating and deleting a saved layout require a second confirming press.

Layouts and the lock setting are private to this web-client profile and survive closing the panel. They save the group placement and scale, not copies of widgets, accounts or deck contents. Relative edge positions adapt to the available monitor area; the block is reduced if necessary to keep it on screen.

The plugin and its separate window process both use the same .NET 10 host selected by Macro Deck. The window uses Win32 and the WebView2 Core controller. End users do not need the .NET SDK. WebView2 Runtime is required separately and is not silently installed.

## Building and testing

Use Windows with .NET SDK 10.0.404 and the official `MacroDeck.Plugin.Cli` 3.1.2. Dependencies are restored only from nuget.org. The Macro Deck SDK packages and the repository-local CLI are pinned to 3.1.2.

```powershell
dotnet tool restore --configfile NuGet.config
dotnet restore DesktopOverlay.slnx --configfile NuGet.config
dotnet build DesktopOverlay.slnx --no-restore
dotnet test DesktopOverlay.slnx --no-restore
node --test tests/panel-layouts.test.cjs
macrodeck-plugin build --source src/DesktopOverlay --output artifacts
macrodeck-plugin validate --artifact artifacts/io.github.murciasindicatolibre.desktop-overlay-0.1.0-beta.2.macroDeckPlugin --level publication
macrodeck-plugin test --artifact artifacts/io.github.murciasindicatolibre.desktop-overlay-0.1.0-beta.2.macroDeckPlugin
```

The official publishing workflow's single-platform handoff failure was fixed on 2026-12-12 in [GitHub-Actions PR 10](https://github.com/Macro-Deck-App/GitHub-Actions/pull/10) and released through `@v1`. This repository keeps native Windows builds, repository tests and stub-host conformance enabled. A successful upload is still separate from Creator Portal review and Store approval.

The window source lives under `src/DesktopOverlay/Window` and is compiled into the plugin assembly. The plugin starts a separate process by passing its assembly and the window mode to the same `dotnet` executable. WebView2 is declared in the plugin project so the Store inventories it with the other NuGet dependencies. Do not commit compiled binaries or a WebView2 profile. The Store workflow uses a Windows runner to exercise the native window.

For a development session, use the **Macro Deck - Real Host** launch profile from `src/DesktopOverlay`, with Macro Deck already running. The first pairing must be approved locally. Supply `MACRO_DECK_PLUGIN_DATA_DIRECTORY` as a private absolute data directory when running outside the installed plugin supervisor. The development pairing state is ignored by Git.

The earlier experimental package id `local.desktop-overlay` is not this public package. A test widget using that id must be replaced with a widget from this plugin after installation. Do not rename this public package id after its first Store release.

## Architecture

The .NET plugin registers one widget type and three actions using the official SDK. An owned companion loads the unmodified local web client through WebView2. A CSS and script adaptation applies only inside that window. Native window regions implement input pass-through, while the widget group is moved and scaled inside a fixed monitor canvas.

The companion uses direct WebView2 rendering and a non-redirected native background. A tested WebView2CompositionControl implementation was discarded because its intermediate capture caused visible drag stutter on the target touchscreen.

## License and Store publication

MIT. See [LICENSE](LICENSE) and [third party notices](THIRD-PARTY.md).

Package id: `io.github.murciasindicatolibre.desktop-overlay`. Publisher: `MurciaSindicatoLibre`.

The official release workflow sends builds to the Macro Deck Creator Portal. The portal reviews and signs Store packages. A GitHub source publication, a passing test report or a locally packed unsigned artifact does not establish Store approval.

No AI service runs in this plugin. The manifest declares AI-assisted text and icon assets. No personal desktop screenshots, profiles or credentials are included in this repository.

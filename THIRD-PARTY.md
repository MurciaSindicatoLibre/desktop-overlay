# Third party components

All compiled dependencies are restored from public NuGet packages. The companion is built from this repository's source during the plugin build. No executable from the earlier Tauri prototype is included.

| Component | Version | License / source |
| --- | --- | --- |
| Macro Deck plugin template | Generated 2026-11-28 | MIT. Original notice retained in `src/DesktopOverlay/Notices/MacroDeck-template-MIT.txt`. |
| MacroDeck.Localization, Plugin.Hosting, Plugin.Protocol, Plugin.Serilog, Sdk, Ui, Ui.Model | 3.1.2 | Apache-2.0. https://github.com/Macro-Deck-App/Macro-Deck |
| Serilog | 4.4.0 | Apache-2.0. https://github.com/serilog/serilog |
| Serilog.Extensions.Hosting, Serilog.Extensions.Logging | 10.0.0 | Apache-2.0. https://github.com/serilog/serilog-extensions-hosting and https://github.com/serilog/serilog-extensions-logging |
| Microsoft.Web.WebView2 | 1.0.4022.49 | Microsoft BSD-style license and notice included in `Notices`. https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4022.49 |
| .NET runtime and Windows Desktop runtime | 10.0.15 | License and third party notices included in `Notices`. Restored from Microsoft's public runtime NuGet packages. |
| Windows SDK .NET projections | 10.0.19041.57 | Resolved by the .NET Windows target framework. https://www.nuget.org/packages/Microsoft.Windows.SDK.NET.Ref/10.0.19041.57 |

The embedded web client is served by the user's own Macro Deck installation. This package does not redistribute Macro Deck's web assets, third party widgets, media artwork, user profiles or credentials.

The project is released under MIT by MurciaSindicatoLibre. The template's original copyright and MIT notice are preserved separately in `src/DesktopOverlay/Notices/MacroDeck-template-MIT.txt`.

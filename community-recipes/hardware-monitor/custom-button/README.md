# Compact Hardware Monitor — Custom Button template

This template displays CPU and RAM load, CPU and GPU temperature, and two storage temperatures in a two-cell-wide tile. It uses ordinary Libre Hardware Monitor variables. Custom Button renders the six independent labels, units and glyphs; the drawing contains the thresholds and missing-reading handling. No additional reader or custom Store plugin is required.

## Requirements

- Macro Deck 3.1.0 (tested on Windows 11 x64).
- [Custom Button 0.49.0](https://macro-deck.app/store/net.ziopuzzle.custombutton), an independent third-party plugin by ziopuzzle. Its template/editor format may change with later releases.
- [Libre Hardware Monitor Plugin](https://macro-deck.app/store/com.itaimarom.libre-hardware-monitor) with the chosen numeric sensors enabled. The CPU and certain storage readings may need its optional elevated-reading helper and PawnIO. Use its documented setup to enable these only if needed.

## Set up the tile

1. Add a new **Custom Button** and resize it to two grid cells wide and one high. Keep its unique default Channel. Create the widget in a test profile or spare space first if the existing deck is important.
2. In **Drawing**, open the editor and use [hardware-monitor.xml](hardware-monitor.xml) as the drawing. Use the contents of [initial.json](initial.json) as Initial JSON. On the JSON tab of the outer Macro Deck editor you can alternatively replace `layout` and `initialValues` using [the example widget data](generated/widget-data.json), keep your existing Channel and `configurationWidgetId`, set `designPreset` to `xml` and `wholeButtonInteraction` to `false`. Save the drawing first. The JSON editor in Macro Deck 3.1.0 rejected attempts to paste a complete event flow, so add the single event/action through its supported editor below.
3. Use Macro Deck's variable browser to identify the six numeric sensor variables for your actual machine. Example sensor names in [sensor-map.example.json](sensor-map.example.json) are illustrative, especially the CPU and SSD names. For an absent or unused sensor, leave the slot unmapped.
4. Open **Actions**, choose **Other (updates and variables)** and add **Display update (1 second)**. Open that event in the Events menu. The target should be **This widget**.
5. Add one **Set display data from JSON** action. Set **Channel** to exactly the widget's own Channel. Paste [display-update.liquid](generated/display-update.liquid) into **Data JSON** and replace the example variable names with your actual ones. For unused slots replace the entire value expression with `null`. The generator below can prepare these substitutions. The action replaces only this widget's live channel data, so use a separate channel for each independent panel.
6. Save and return to the deck. The values should change while the tile is visible. No actions need to be attached to a press. If the drawing is blank, confirm the plugin is active, the event targets this widget, and the action's Channel matches. In Custom Button's Diagnostics, refresh the data view to inspect live keys. A missing reading is a gray dash, while a numeric zero is shown as zero.

The update is a single JSON action, not six separate flows. Numeric values are rounded to whole units in Macro Deck before transmission, and unavailable values are sent as JSON null. Initial JSON provides the labels, colors' thresholds and units; the live payload replaces only readings, and therefore does not override those defaults.

## Customize

The six reading keys are `cpuLoad`, `ramLoad`, `cpuTemp`, `gpuTemp`, `ssd1Temp`, and `ssd2Temp`. Change each key's `Label`, `Icon`, and `Unit` entries in Initial JSON. For temperature slots edit the corresponding `Warm` and `Hot` numeric values. Keep `Warm < Hot`. Example Celsius thresholds are deliberately adjustable display preferences, not manufacturer specifications or safety limits. If the sensor uses Fahrenheit, adjust both thresholds and unit. Temperature colors are green below Warm, amber from Warm, red from Hot. Unknown or invalid data is gray. Usage text is neutral. The template does not alter fan control or hardware settings.

If you prefer automated preparation, Node.js (no third-party dependencies) can generate the two copyable files from your sensor mapping:

```bash
node generate.mjs sensor-map.example.json generated
node --test generate.test.mjs
```

Use the generated drawing data as described in step 2 and the generated Liquid for the action in step 5. The optional third argument gives the drawing a named channel; by default the generator creates a unique name. The action channel is configured in Macro Deck separately. The generator and template do not read any local Macro Deck data or credentials.

## Validation

Tested with the Store-installed Custom Button 0.49.0, Macro Deck 3.1.0 and Libre Hardware Monitor on Windows 11, in an isolated profile. Six live values refreshed automatically, including both SSDs. The real client displayed all labels without truncation in a 232 × 111 pixel, 2 × 1 tile, and updated the CPU readings over time. Explicit synthetic values confirmed the same native renderer shows `0 %`, amber at CPU 75°C, red at GPU 85°C, green at SSD 54°C, and a gray dash for an absent SSD. Restoring the live action restored all actual readings. No hardware temperature changes were induced for testing.

The attached [NUnit fixture](HardwareMonitorTemplateTests.cs) uses the upstream Custom Button 0.49.0 renderer and real `Set display data from JSON` action to test initial absence, six independent readings, threshold boundaries, unavailable-data recovery, and independent channels (3 passed). Copy it into that repository's `tests` folder, set `HW_TEMPLATE_DIRECTORY` to this folder's absolute path, and run `dotnet test tests/Ziopuzzle.CustomButton.Tests.csproj -c Release --filter FullyQualifiedName~HardwareMonitorTemplateTests`. The Node generator tests also passed (2). Additional OS and client versions have not been tested.

Source references: [Custom Button source and documentation](https://github.com/ziopuzzle/MacroDeck3-CustomButton), [actions and updates](https://github.com/ziopuzzle/MacroDeck3-CustomButton/blob/main/docs/actions.md), [Libre Hardware Monitor source](https://github.com/dominic25/ItaiMarom.LibreHardwareMonitorPlugin-v3). Community template, MIT license.


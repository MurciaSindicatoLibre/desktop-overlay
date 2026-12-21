# Compact hardware monitor for Macro Deck 3

> **Custom Button alternative:** [The verified Custom Button 0.49.0 template](custom-button/README.md) provides the drawing XML, initial JSON, and a single live-update action as requested by the Libre Hardware Monitor maintainer.

A reusable two-column, six-reading Action Button template using sensors already supplied by [Libre Hardware Monitor Plugin](https://macro-deck.app/store/com.itaimarom.libre-hardware-monitor). It uses a dark background, separate labels with icons, and independent temperature colors. It does not run extra hardware polling or modify fan control.

## Use on another computer

1. Install Libre Hardware Monitor Plugin, select CPU load, RAM load, CPU temperature, GPU temperature and up to two drive temperatures in its sensor window. If CPU or drive temperature is unavailable, use the plugin's documented PawnIO/elevated readings option only if desired. The exact variable names differ between systems. In Macro Deck's variable browser, record the name of each selected numeric sensor and its unit. The sample names for CPU and drives are illustrative.
2. Copy `sensors.example.json` to `sensors.json`. Replace `variable` with your own sensor names and edit the captions, display units and warm/hot thresholds. Delete a row if it does not apply to your machine. Thresholds are display preferences, examples in Celsius, not manufacturer temperature limits. Set a different pair for each component if necessary. If a sensor reports Fahrenheit, change its unit and thresholds accordingly.
3. With Node.js installed, run `node generate.mjs sensors.json generated`. The script only reads the sensor map and produces `generated/widget-data.json` and `generated/color-variables.json`. It does not access the live deck or any account. A pre-generated example is provided for inspection. You can also follow the manual procedure below without Node.js.
4. In Macro Deck's Variables page, create one **Color** variable for each entry in `color-variables.json`. Give it the listed name and switch the value to template mode using the `{{ }}` control. Paste its `template`. You can use a distinct prefix for several independent panels (`node generate.mjs sensors.json generated office_hw`).
5. Add a new Action Button, expand it to two grid cells wide and one high. Open its widget editor and switch to JSON. Paste the contents of `widget-data.json` in the widget data editor, inspect the preview, and save. If your Macro Deck version wraps the data in a `data` field, replace just that object. The resulting button has no actions. For versions where the editor uses a different schema, create the labels manually as described below.

## Manual setup / adapting to editor changes

Create an Action Button with a dark background (`#1a1a1a`), no action flows and six independent labels. Put three labels in each column at horizontal positions 5% and 95%, and vertical positions 28%, 50%, 72%. Set font size about 12%. Use the label text and color expression from the corresponding JSON entries; the first label is stored at the root and the others in `extraLabels`. The CPU and RAM load text stays neutral. Each temperature label follows its own Color variable. Missing readings render a dash and gray color. If the numeric variable already displays its own unit in your editor, remove the appended duplicate unit in the label. Confirm the result with your real readings; change positions or font size for your deck's dimensions.

The recipe is based on a working Macro Deck 3.1.0 Action Button with Libre Hardware Monitor, visible in the transparent desktop panel. The generator is tested with Node's built-in test runner (`node --test generate.test.mjs`). It does not require Desktop Overlay, but works with a normal Macro Deck client or the overlay. It is not a new Store package; the native plugin author can turn this design into a configurable widget without adding another hardware data source.

References: [Libre Hardware Monitor plugin configuration](https://github.com/dominic25/ItaiMarom.LibreHardwareMonitorPlugin-v3), [Macro Deck variables and templates](https://docs.macro-deck.app/features/variables/), [Macro Deck color variables](https://docs.macro-deck.app/guide/tips/).


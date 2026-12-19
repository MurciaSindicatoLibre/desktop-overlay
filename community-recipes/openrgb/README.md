# RGB panel for Macro Deck and OpenRGB (Windows)

A community helper that can be launched by a Macro Deck Action Button. It selects explicitly configured controllers and restores a chosen hardware lighting mode for each one, or animates a Direct-only controller with a software rainbow. The controller list is resolved afresh using exact names and optional location/serial values, so it does not depend on fixed device indexes. The sample settings are fictional; use your own device list.

## Requirements and setup

1. Install OpenRGB from [openrgb.org](https://openrgb.org/) and enable its SDK server on `127.0.0.1:6742`. Confirm each intended device works in OpenRGB first. Do not have a different RGB program or an OpenRGB Effects page painting the same LEDs.
2. With the .NET 10 SDK, build this folder using `dotnet publish RgbPanel.csproj -c Release -o publish`. The resulting app uses the .NET 10 runtime. Copy `settings.example.json` as `publish/settings.json` and enter the actual absolute paths to OpenRGB and a separate writable CLI client-config folder. Start with an empty `Targets` array.
3. Run `publish\RgbPanel.exe list` (from a terminal use `Start-Process .\publish\RgbPanel.exe -ArgumentList list -Wait`). This is read-only and writes `devices.json` alongside the executable. It lists controller names, locations, serials, LED counts and modes. The list is local; don't share serials or locations unless needed. Add targets by copying the exact name and, when needed, location or serial from that device. Each match must be unique. For a hardware animation, choose a mode from its list. For Direct-only controllers use `software-rainbow`; the speed, seconds for a full cycle, is configurable. If the device has an `Off` mode, set `OffMode` to `Off` as well. Every selected target must support Direct. All targets are validated before any changes.
4. Run `off`, then `on`, then `off` from the terminal to check the actual hardware. See `rgb-panel.log` for errors. In Macro Deck create an Action Button, choose System → Launch application, select `RgbPanel.exe`, set the arguments to `toggle`, and leave elevation disabled. The program stores state alongside itself, keyed to the current OpenRGB server process. After a server restart, the first toggle requests ON. Do not control the same targets with two helpers or external effects.

## Optional Windows startup

OpenRGB must be running before the button can act. In Windows Task Scheduler, configure one user-logon task for *your* OpenRGB installation. Use a scoped OpenRGB configuration that enables only the devices you really want dark; the global startup color affects every detected controller. A working starting point for the action (adjust paths) is:

```text
--config "C:\Tools\OpenRGB\tower-config" --server --server-host 127.0.0.1 --server-port 6742 --noautoconnect --mode Direct --color 000000
```

Set a 30-second delay after logon, restart on failure once per minute up to three attempts, and disallow overlapping instances. If memory detection requires administrator rights, grant them only when configuring this task yourself and use an installation/configuration path you trust and control. Test the task from a logged-in session before rebooting. The lights may remain lit before login and during the delay. To undo, disable or delete the task and remove the Macro Deck action; no automatic task installer is provided.

## Behavior and limitations

- Native modes are selected after explicitly writing white in Direct mode, which has helped hardware that remained dark after a mode-only change. The off path writes black to each selected device first, then optionally selects its own Off mode.
- `software-rainbow` produces an approximation of a rainbow by sending RGB frames at eight updates per second. It does not claim to reproduce a vendor-specific animation. It stops with the button, server exit or changed device list. If hardware or configuration changes, turn off and on again; avoid rescanning while an operation is running.
- The helper is an independent preview, not a packaged Macro Deck Store plugin. It has no access to the Macro Deck profile or credentials. The local SDK protocol is documented at [OpenRGB SDK](https://github.com/CalcProgrammer1/OpenRGB/blob/master/Documentation/OpenRGBSDK.md). Hardware behavior may vary.
- `RgbPanel.exe self-test` checks duplicate-name selection and rainbow frames. The original implementation was validated with two Corsair DDR5 devices, an ASUS motherboard and a Palit RTX 4070, including button on/off and a real restart with the delayed task. The generalized implementation also has a read-only device list check and local self-test. A maintainer can reuse the sequencing and fallback in the existing OpenRGB plugin's TCP connection and action lifecycle.


# Custom Windows mod (`CW`) for osu!lazer

Adds a custom hit-window conversion mod to the osu! ruleset, intended for offline practice.

## Features

- **300 / 100 / 50 windows** configured by **OD (0–11)**. OD 11 matches vanilla's tightest windows (300 = ±13.5 ms) and OD 0 is the widest (300 = ±79.5 ms). Hovering a window slider shows the resulting timing in ms in its tooltip.
- **Per-window enable checkbox** next to each slider. Turning a window off greys out its slider; the last active window cannot be unchecked.
- **Miss window** configured directly in milliseconds (±, default 400 ms).
- Sliders **follow the current beatmap's OD** until changed. Once changed, the override is kept across beatmap changes and saved in mod presets (like Difficulty Adjust). The reset button returns to prefilling from the current beatmap.
- Incompatible with Classic and Target Practice.

## Build / run (Linux x64)

Requires the .NET 10 SDK.

```bash
dotnet publish osu.Desktop/osu.Desktop.csproj -c Release -r linux-x64 --self-contained true -o ../App
```

This branch also contains the isolation changes used by the custom practice build:

- Separate game data directory (`../data` next to the app, overridable with `OSU_CUSTOM_DATA_DIR`), fresh guest profile, no profile copying.
- Unique game/IPC names and the auto-updater disabled.

Intended for offline play only.

## Source files

- `osu.Game.Rulesets.Osu/Scoring/CustomOsuHitWindows.cs` — configurable hit windows with per-window enable flags.
- `osu.Game.Rulesets.Osu/Mods/OsuModCustomHitWindows.cs` — the mod and its settings.
- `osu.Game.Rulesets.Osu/Mods/HitWindowSettingsControl.cs` — checkbox + OD slider control with ms tooltip, beatmap prefilling and reset support.
- `osu.Game.Rulesets.Osu/OsuRuleset.cs` — registers the mod.
- `osu.Game/Configuration/SettingSourceAttribute.cs` — `HiddenFromUI` setting flag used by the composite settings control.
- Tests: `osu.Game.Rulesets.Osu.Tests/Mods/CustomOsuHitWindowsTest.cs`, `TestSceneOsuModCustomHitWindows.cs`, `TestSceneOsuModCustomHitWindowsSettings.cs`, and `osu.Game.Tests/Visual/UserInterface/TestSceneModSelectOverlay.cs`.

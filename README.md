# KanzenChikan2 Excitement Preview

[![License](https://img.shields.io/github/license/me1onpan/kanzenchikan2-excitement-preview)](LICENSE)

A BepInEx 6 plugin for KanzenChikan2 that previews this turn's Excitement Level gain or drop before you use a command.

**English** | [简体中文](README.zh-Hans.md)

KanzenChikan2 Excitement Preview is a BepInEx plugin for KanzenChikan2 (完全痴○2). When you hover over a command, the plugin shows how much the Excitement Level will rise this turn if you use that command. On Stay Alert, the plugin shows how much the Excitement Level will drop instead. The assembly is named `KC2ExcitementPreview`.

This plugin is for an adult game and is intended for players aged 18 and over. Testing so far covers only game Ver1.1 in the Solo Molester route, not other versions or the Group Molestation route.

## Features

- **Preview segment on the gauge.** The plugin draws a translucent, pulsing segment on top of the current fill. Its length matches this turn's gain, and the segment stops at the top of the gauge.
- **Preview number.** The plugin appends `+N` to the game's own Excitement Level number, in the same color.
- **Gain calculation.** The gain accounts for Intensity, leaves out active commands that the new command would replace, and stops at the current Excitement Level cap.
- **Stay Alert drop.** The drop is 100 divided by Overall Intensity, and the Excitement Level never goes below 0. The part of the fill that Stay Alert will remove turns dark and pulses, and the number shows `-N`.
- **Hotkey toggle.** Press <kbd>F8</kbd> to turn the preview on or off. You can change the key in the configuration.

## Install

No prebuilt releases are available yet, so you need to build from source.

### Requirements

| Requirement | Version | Notes |
| --- | --- | --- |
| KanzenChikan2 | Ver1.1 | Other versions have not been tested |
| [BepInEx](https://builds.bepinex.dev/projects/bepinex_be) | `6.0.0-be.793` | Choose `BepInEx-Unity.IL2CPP-win-x64` |
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | 10 | Needed to build the plugin and run the tests; the test project targets .NET 10 |

### Steps

1. **Install BepInEx.** Extract the BepInEx archive into the game folder, next to `KanzenChikan2.exe`. Launch the game once and close it after it reaches the title screen. This generates `BepInEx/interop`, which the build needs.

2. **Get the source.**

   ```sh
   git clone https://github.com/me1onpan/kanzenchikan2-excitement-preview.git
   cd kanzenchikan2-excitement-preview
   ```

3. **Set the game folder.** Create `local.props` in the repository root and point `GameDir` at the folder that contains `KanzenChikan2.exe`:

   ```xml
   <Project>
     <PropertyGroup>
       <GameDir>C:\path\to\KanzenChikan2</GameDir>
     </PropertyGroup>
   </Project>
   ```

4. **Build.** The build copies the plugin to `BepInEx/plugins/KC2ExcitementPreview/`.

   ```sh
   dotnet build src/KC2ExcitementPreview
   ```

## Usage

Start the game and enter the groping phase. Hover over a command and the preview segment appears on the excitement gauge, with `+N` after the number. On Stay Alert, the number shows `-N`. Move the cursor away and the preview disappears.

The plugin previews only commands that a click would use. A click on an active command deactivates it, so hovering over an active command shows no preview.

## Configuration

BepInEx creates `BepInEx/config/kanzenchikan2.excitement-preview.cfg` the first time you launch the game with the plugin installed.

| Option | Default | Description |
| --- | --- | --- |
| `Enabled` | `true` | Whether the preview is shown. The hotkey toggles this value. |
| `ToggleKey` | `F8` | Hotkey that toggles the preview, as an [Input System key name](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.11/api/UnityEngine.InputSystem.Key.html). Set it to `None` to disable the hotkey. |

## FAQ

**Does it work with other game versions or the Group Molestation route?**

Testing hasn't covered them yet. The plugin reads the game's command data at runtime, so it may work. If you try it, please report the result in an issue.

**Does it handle the No Climax Order?**

It may. The plugin clips the gain to the cap the game currently uses, and the No Climax Order sets that cap to 800. Testing hasn't covered this case yet.

**Why does Stay Alert drop less at a higher Overall Intensity?**

The game divides 100 by Overall Intensity. Stay Alert drops 200 at 0.5x, 100 at 1.0x and 50 at 2.0x, and the Excitement Level never goes below 0. The game's tutorial also says that a lower Overall Intensity makes Stay Alert drop the Excitement Level more.

**Why does a toy or similar command preview a gain of 0?**

Some commands, such as toys, intercourse, undressing and accessories, add nothing on the turn you use them and only start adding Excitement Level from the next turn. The preview reflects that rule.

## Support

Bugs and feature requests: [GitHub Issues](https://github.com/me1onpan/kanzenchikan2-excitement-preview/issues)

## Contributing

Pull requests are welcome. To set up your environment, follow [Install](#install). The gain calculation is in `KC2ExcitementPreview.Core`. That project has no game dependencies and has its own unit tests:

```sh
dotnet test
```

## License

[MIT](LICENSE) © 2026 Melonpan

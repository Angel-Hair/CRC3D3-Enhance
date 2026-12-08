# CRC3D3 Enhance

**English** · [简体中文](README.md)

A quality-of-life mod for *カスタムロマンスシティ3D3 / Custom Romance City 3D3*: frame-rate unlock,
first-person view and free look.

## Compatibility

| Item | Version | Link |
|---|---|---|
| Game | CRC3D3 (1.3.1) | [Game update patches](https://crc3d3.jp/update/) |
| BepInEx | 5.4.23.2 or newer 5.4.x | [BepInEx Releases](https://github.com/BepInEx/BepInEx/releases) |
| Plugin | 0.4.0 | - |

## Features

| Feature | What it does | Default key | Notes |
|---|---|---|---|
| Mod menu | One window for every setting and for rebinding hotkeys | F12 | - |
| Frame-rate unlock | Removes the game's FPS cap | Toggle in the menu | - |
| First person | Toggles a first-person camera | V | Works while free-roaming and during sex scenes, including arm-in-arm and hand-holding |
| Free look | In first person, decouples the camera from the body: A/D turns, W/S moves along the body | B | Only in first person |

All keys can be rebound on the **Hotkeys** page. Bindings are stored in `BepInEx\config\crc3d3.enhance.cfg`.

### Normal vs. free look

| Input | Normal | Free look |
|---|---|---|
| Mouse | Turns the camera, the body follows while moving | Turns the view only (limited by "Yaw limit") |
| A/D | Strafes | Turns the body (speed is configurable) |
| W/S | Along the camera | Along the body, S is slower |
| Recenter | Inactive | Active (must be enabled) |

## Interface language

| Value | Behaviour |
|---|---|
| Auto (default) | Chinese (Simplified or Traditional) system language → Simplified Chinese, everything else → English |
| 简体中文 | Always Simplified Chinese |
| English | Always English |

- Switch instantly in the menu under **System → Language**, no restart needed; you can also edit
  `[General] Language` in the config file.
- Only Chinese and English are maintained. Other languages have no translation and fall back to
  English by the rule above.
- Config-file comments are written in the language that was active when the file was first created;
  after switching languages the comments change on the next save.
- **Logs are always English**, which keeps them searchable.

## Installation

1. Download `BepInEx_win_x64_5.4.x` from [BepInEx Releases](https://github.com/BepInEx/BepInEx/releases)
   and extract it into the game root (next to `CRC 3D 3.exe`). Run the game once and confirm a
   `BepInEx` folder was created.
2. Download `crc3d3-enhance-<version>.zip` from the Releases page and **extract it into the game root**,
   merging with the existing folders. The result should look like this:

   ```text
   CRC 3D 3.exe
   BepInEx/
   └─ plugins/
      └─ Crc3d3.Enhance/
         ├─ Crc3d3.Enhance.dll
         ├─ README.md
         ├─ README.en.md
         ├─ LICENSE
         └─ build-info.json
   ```

3. Start the game. `BepInEx\LogOutput.log` should contain
   `CRC3D3 Enhance 0.4.0 loaded` and `[I18N] language=...`.
4. Press **F12** to open the menu.

The archive only contains this plugin folder; no game file is overwritten.

## Uninstall

Delete `BepInEx/plugins/Crc3d3.Enhance/`. Nothing in the game installation is modified.

## Known issues

- The game only has a forward walk animation — no strafing or backwards motion: normal-mode A/D,
  free-look turning in place and backwards movement with S all reuse the forward animation (lower
  "Backward speed" to make it less obvious).
- The first-person camera follows the game's native head bone, so the head bob from walking/running
  is preserved.
- First person only works while free-roaming in the city and during the main phase of night battles.
  Story/ADV scenes, photo mode, minigames and the native `FPSCamera` take the camera back, and the
  mod exits.
- During night battles the mod takes over mouse input while first person is active and restores it
  afterwards.
- After switching the language, status lines that are **already on screen** keep the old language
  until the next state update; page titles and settings change immediately.
- The mod never touches save files or the game's own `config.cfg`; it only writes
  `BepInEx\config\crc3d3.enhance.cfg`.

## Layout

```text
src\Crc3d3.Enhance\
  Plugin.cs                 Entry point / lifecycle
  PluginInfo.cs             Plugin id and version (single source of truth for releases)
  Config\ModConfig.cs       BepInEx config, language resolution and migrations
  I18n\                     Lang (detection) / S (accessors) / StringTable (strings) / Reason
  UI\                       IMGUI framework, styles, pages
  UI\SettingsMenu.cs        Settings window
  Game\ViewRig.cs           Camera yaw vs. body yaw model
  Game\MoveAdapter.cs       Movement direction and turning
  Game\FirstPersonController.cs  Sessions, camera pose, hiding and clipping
  Game\FpsDriver.cs         Frame-start update (execution order -10000)
  Patches\HarmonyPatches.cs Harmony patches
build\build.ps1             Build (-Pack for the zip, -Deploy into the game)
build\package.py            Release assembly and source/DLL consistency check
tools\i18n_check.py         String-table checker
dist\                       Build output (DLLs committed, used by CI to package)
doc\                        Design notes (Chinese only)
```

## Building

Requires the .NET SDK, the game's `Managed` folder, BepInEx's `core` folder and Python 3.10+
(for packaging and checks):

```powershell
pwsh -NoProfile -File .\build\build.ps1 -GameDir '<game dir>'
```

Outputs:

- `src\Crc3d3.Enhance\bin\Release\Crc3d3.Enhance.dll`
- `dist\BepInEx\plugins\Crc3d3.Enhance\` (same contents as the release archive)

Deploy into the game (close the game first):

```powershell
pwsh -NoProfile -File .\build\build.ps1 -GameDir '<game dir>' -Deploy
```

Build the release archive:

```powershell
pwsh -NoProfile -File .\build\build.ps1 -GameDir '<game dir>' -Pack
# -> crc3d3-enhance-0.4.0.zip
```

Note: the DLLs under `dist\` are committed on purpose. CI machines do not have the game assemblies
and therefore cannot compile the plugin; the committed DLL is what CI packages. After changing
`src\`, rebuild and commit `dist\`, otherwise `python build\package.py --verify-source` fails.

## License

Code and documentation are released under the MIT License, see [LICENSE](LICENSE).

The game and its assets belong to KISS; this repository contains no game files.
At runtime the mod depends on BepInEx 5 (LGPL-2.1) and the HarmonyX shipped with BepInEx (MIT);
both are installed by the user and are not redistributed here.

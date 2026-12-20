# CRC3D3 Enhance

**English** · [简体中文](README.md)

A quality-of-life mod for *カスタムロマンスシティ3D3 / Custom Romance City 3D3* that adds
frame-rate unlock, first-person view, free look and other improvements.

## Compatibility

| Item | Version | Link |
|---|---|---|
| Game | CRC3D3 (1.4.6) | [Game update patches](https://crc3d3.jp/update/) |
| BepInEx | 5.4.23.2 or newer 5.4.x | [BepInEx Releases](https://github.com/BepInEx/BepInEx/releases) |

## Main features

| Feature | What it does | Default key | Notes |
|---|---|---|---|
| Mod menu | One window for every setting and for rebinding hotkeys | F12 | - |
| Frame-rate unlock | Removes the game's FPS cap | Toggle in the mod menu | The in-game FPS text size is adjustable |
| First person | Toggles a first-person camera | V | Works in the city during free roam and in night battles, including arm-in-arm and hand-holding; night battles start in free look |
| Free look | In city first person, decouples the camera from the body: A/D turns, W/S moves along the body | B | City first person only |
| Protagonist stealth | Hides or shows the protagonist's whole body (body, clothes, accessories, etc.) | H | Free roam and night battles |

**Also, press ALT to force the mouse cursor out or back when the game has captured it.**

All keys can be rebound on the **Hotkeys** page. Bindings are saved to `BepInEx\config\crc3d3.enhance.cfg`.

### Free look controls

| Input | Normal | Free look |
|---|---|---|
| Mouse | Turns the camera; the body follows while moving | Turns only the player camera |
| A/D | Strafes the character left/right | Rotates the body (speed configurable) |
| W/S | Along the camera direction | Along the body direction |
| Recenter | Inactive | Active (must be enabled; triggered by mouse stillness) |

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
   `CRC3D3 Enhance 1.0.5 loaded` and `[I18N] language=...`.
4. Press **F12** to open the menu.

The archive only contains this plugin folder; no game file is overwritten.

## Uninstall

Delete `BepInEx/plugins/Crc3d3.Enhance/`. Nothing in the game installation is modified.

## Known issues and notes

- The game only has a forward walk animation — no strafing or backwards motion: normal-mode A/D
  strafing, free-look turning in place and backwards movement with S all reuse the forward animation
  (lower "Backward speed" to make it less obvious).
- The default first-person camera position follows the game's native head bone, preserving head bob
  from walking/running (except for the night-battle fixed camera).
- First person only works during city free roam and the night-battle main phase. First person exits
  automatically while story ADV, photo mode, minigames or the native `FPSCamera` hold the camera;
  night battles need a manual V press, and changing positions keeps first person active.
- During night battles the mod takes over mouse input while first person is active and restores it
  afterwards.
- The mod never modifies save files or the game's `config.cfg`; it only writes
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
  Game\FirstPersonController.cs  Sessions, camera pose and the night-battle fixed camera
  Game\FovController.cs          The single writer for camera FOV (game baseline + third/first-person offsets)
  Game\RomanceViewRig.cs        Base pose and relative-offset model for night-battle first person
  Game\ProtagonistVisibility.cs   The single writer for protagonist renderer visibility
  Game\GlobalStealthController.cs Global protagonist stealth (H)
  Game\FpsDriver.cs         Frame-start update (execution order -10000)
  Patches\HarmonyPatches.cs Harmony patches
build\build.ps1             Build (-Pack for the zip, -Deploy into the game)
build\package.py            Release assembly and source/DLL consistency check
tools\i18n_check.py         String-table checker
dist\                       Build output (DLLs committed, used by CI to package)
doc\                        Project documentation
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
# -> crc3d3-enhance-1.0.5.zip
```

## License

Code and documentation are released under the MIT License, see [LICENSE](LICENSE).

# CRC3D3 体验增强插件

本MOD旨在为 《カスタムロマンスシティ3D3 / Custom Romance City 3D3》 提供帧率解锁、第一人称等提高游戏体验的一系列功能。

## 适配版本

| 项 | 版本 | 相关 |
|---|---|---|
| 游戏 | CRC3D3（1.3.1） | [游戏更新补丁地址](https://crc3d3.jp/update/) |
| BepInEx | 5.4.23.2 起（更新的 5.4.x 均可） | [BepInEx Releases](https://github.com/BepInEx/BepInEx/releases) |

## 功能简介

| 功能 | 简介 | 默认键 | 备注 |
|---|---|---|---|
| MOD界面 | 统一显示各项功能的配置菜单，以及管理快捷键 | F12 | - |
| 帧率解锁 | 解除游戏FPS限制 | 在MOD界面配置开启 | - |
| 第一人称 | 按键切换第一人称（仅在自由活动和夜战生效，支持抱臂和拉手） | V | 第一人称模式下，按住鼠标左键可保持移向的同时自由转向（类塔科夫操作） |

按键都可以在菜单的“快捷键”页修改。改键会保存到 `BepInEx\config\crc3d3.modmenu.cfg`。

## 安装

1. 从 [BepInEx Releases](https://github.com/BepInEx/BepInEx/releases) 下载 `BepInEx_win_x64_5.4.x`，
   解压到游戏根目录（与 `CRC 3D 3.exe` 同级）。启动游戏一次，确认根目录出现 `BepInEx` 文件夹。
2. 将 `dist\BepInEx\plugins\Crc3d3.ModMenu\Crc3d3.ModMenu.dll` 复制到游戏目录：
   `BepInEx\plugins\Crc3d3.ModMenu\Crc3d3.ModMenu.dll`
3. 启动游戏。日志在 `BepInEx\LogOutput.log`，应出现 `CRC3D3体验增强插件 0.1.2 loaded`。
4. 默认按 **F12** 打开菜单。

## 卸载

删除 `BepInEx/plugins/Crc3d3.ModMenu/` 即可，游戏原始文件未改动。

## 已知问题与注意事项

- 第一人称身体跟随镜头时，A/D/S 都维持原版向前移动动画，游戏原生没有对应侧移/后退动画，视觉上则呈现出滑步效果。
- 第一人称镜头位置始终跟随游戏原生头部骨骼，保留了走路/跑步的头部起伏。
- 第一人称只在城市自由活动和SEX中生效，剧情 ADV、拍照、小游戏、原生 `FPSCamera` 占用相机时自动退出。
- SEX中，第一人称激活期间，鼠标操作会被插件完全接管：完全由 `@RomanceCamera` 控制，临时屏蔽 `UltimateOrbitCamera` 的鼠标输入（中键/右键/滚轮），退出后恢复。
- 本 MOD 不修改游戏存档和游戏 `config.cfg` ，只写自己的 `BepInEx\config\crc3d3.modmenu.cfg`。

## 目录

```text
src\Crc3d3.ModMenu\
  Plugin.cs                 入口/生命周期
  Config\ModConfig.cs       BepInEx 配置
  UI\                       IMGUI 框架、样式
  Game\                     各功能实现
  Patches\HarmonyPatches.cs Harmony 补丁
build\build.ps1
doc\开发笔记.md              逆向结论、踩坑记录、开发约定
dist\                       发布产物
```

## 自行构建

需要 .NET SDK、游戏 `Managed` 目录和 BepInEx `core`：

```powershell
pwsh -NoProfile -File .\build\build.ps1 -GameDir '<游戏目录>'
```

产物：

- `src\Crc3d3.ModMenu\bin\Release\Crc3d3.ModMenu.dll`
- `dist\BepInEx\plugins\Crc3d3.ModMenu\Crc3d3.ModMenu.dll`

部署：

```powershell
pwsh -NoProfile -File .\build\build.ps1 -GameDir '<游戏目录>' -Deploy
```

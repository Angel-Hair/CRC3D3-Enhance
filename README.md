# CRC3D3 体验增强插件

本MOD旨在为 《カスタムロマンスシティ3D3 / Custom Romance City 3D3》 提供帧率解锁、第一人称、自由视角等提高游戏体验的一系列功能。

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
| 第一人称 | 按键切换第一人称（自由活动和夜战生效，支持抱臂和拉手） | V | 夜战主阶段可配置为自动进入 |
| 自由视角 | 按下切换：镜头与身体解耦，A/D 转身、W/S 沿身体前后 | B | 切换式；城市与夜战通用 |

按键都可以在菜单的“快捷键”页修改。改键会保存到 `BepInEx\config\crc3d3.enhance.cfg`。

### 两种视角的操作差别

| 操作 | 普通模式 | 自由视角 |
|---|---|---|
| 鼠标 | 转镜头，移动时身体跟随 | 只转视线（受“左右限制”） |
| A/D | 横移 | 转身（速度可配置） |
| W/S | 沿镜头方向 | 沿身体方向，S 降速 |
| 回中 | 不生效 | 生效（需开启） |

## 安装

1. 从 [BepInEx Releases](https://github.com/BepInEx/BepInEx/releases) 下载 `BepInEx_win_x64_5.4.x`，
   解压到游戏根目录（与 `CRC 3D 3.exe` 同级）。启动游戏一次，确认根目录出现 `BepInEx` 文件夹。
2. 将 `dist\BepInEx\plugins\Crc3d3.Enhance\Crc3d3.Enhance.dll` 复制到游戏目录：
   `BepInEx\plugins\Crc3d3.Enhance\Crc3d3.Enhance.dll`
3. 启动游戏。日志在 `BepInEx\LogOutput.log`，应出现 `CRC3D3体验增强插件 0.3.0 loaded`。
4. 默认按 **F12** 打开菜单。

### 从 0.2.x 升级

0.3.0 起插件标识、程序集与插件目录统一为 `Crc3d3.Enhance`。旧的 `BepInEx\plugins\Crc3d3.ModMenu\` 必须删除（`build.ps1 -Deploy` 会自动清理），否则两个插件会同时加载、重复打补丁。旧配置 `crc3d3.modmenu.cfg` 会在首次启动时自动导入到 `crc3d3.enhance.cfg`，导入后旧文件可以删掉。

## 卸载

删除 `BepInEx/plugins/Crc3d3.Enhance/` 即可，游戏原始文件未改动。

## 已知问题与注意事项

- 游戏动画只有前进一套，没有侧移和后退动作：普通模式 A/D 横移、自由视角原地转身、S 后退都沿用前进动画（可用“后退速度”降低违和感）。
- 第一人称镜头位置始终跟随游戏原生头部骨骼，保留了走路/跑步的头部起伏。
- 自由视角只改变朝向与位移，不改变动画。
- 回中只在自由视角与夜战中生效；普通模式下身体始终追镜头，没有可回正的偏角。
- 第一人称只在城市自由活动和夜战主阶段生效，剧情 ADV、拍照、小游戏、原生 `FPSCamera` 占用相机时自动退出。
- 夜战中，第一人称激活期间鼠标操作由插件接管，退出后恢复。
- 本 MOD 不修改游戏存档和游戏 `config.cfg` ，只写自己的 `BepInEx\config\crc3d3.enhance.cfg`。

## 目录

```text
src\Crc3d3.Enhance\
  Plugin.cs                 入口/生命周期
  Config\ModConfig.cs       BepInEx 配置与迁移
  UI\                       IMGUI 框架、样式、页面
  UI\SettingsMenu.cs        设置菜单窗口
  Game\ViewRig.cs           镜头朝向与身体朝向的模型
  Game\MoveAdapter.cs       位移方向与转身
  Game\FirstPersonController.cs  第一人称会话、相机位姿、隐藏与裁剪
  Game\FpsDriver.cs         帧首推进（执行序 -10000）
  Patches\HarmonyPatches.cs Harmony 补丁
build\build.ps1
doc\镜头与移动.md            镜头、朝向、移动的实现约定与公式
doc\开发笔记.md              逆向结论、踩坑记录、开发约定
dist\                       发布产物
```

## 自行构建

需要 .NET SDK、游戏 `Managed` 目录和 BepInEx `core`：

```powershell
pwsh -NoProfile -File .\build\build.ps1 -GameDir '<游戏目录>'
```

产物：

- `src\Crc3d3.Enhance\bin\Release\Crc3d3.Enhance.dll`
- `dist\BepInEx\plugins\Crc3d3.Enhance\Crc3d3.Enhance.dll`

部署：

```powershell
pwsh -NoProfile -File .\build\build.ps1 -GameDir '<游戏目录>' -Deploy
```

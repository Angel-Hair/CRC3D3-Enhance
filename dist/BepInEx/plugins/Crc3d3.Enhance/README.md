# CRC3D3 体验增强插件

**简体中文** · [English](README.en.md)

本MOD旨在为 《カスタムロマンスシティ3D3 / Custom Romance City 3D3》 提供帧率解锁、第一人称、自由视角等提高游戏体验的一系列功能。

## 适配版本

| 项 | 版本 | 相关 |
|---|---|---|
| 游戏 | CRC3D3（1.3.1） | [游戏更新补丁地址](https://crc3d3.jp/update/) |
| BepInEx | 5.4.23.2 起（更新的 5.4.x 均可） | [BepInEx Releases](https://github.com/BepInEx/BepInEx/releases) |

## 主要功能简介

| 功能 | 简介 | 默认键 | 备注 |
|---|---|---|---|
| MOD界面 | 统一显示各项功能的配置菜单，以及管理快捷键 | F12 | - |
| 帧率解锁 | 解除游戏FPS限制 | 在MOD界面配置开启 | 游戏内帧数显示可调字号 |
| 第一人称 | 按键切换第一人称 | V | 城市自由活动和夜战生效，支持抱臂和拉手；夜战进入后默认为自由视角 |
| 自由视角 | 城市第一人称下，将镜头与身体解耦，A/D 转身、W/S 沿身体前后 | B | 仅城市第一人称生效 |
| 主角隐身 | 全局隐藏/显示主角全身（身体、衣服、配饰等） | H | 自由活动与夜战有效 |

**另外，按ALT键可在鼠标被接管时，强制呼出/隐藏鼠标。**

按键都可以在菜单的“快捷键”页修改。改键会保存到 `BepInEx\config\crc3d3.enhance.cfg`。

### 自由视角的操作差别

| 操作 | 普通模式 | 自由视角 |
|---|---|---|
| 鼠标 | 转镜头，移动时身体跟随 | 只转玩家摄像头 |
| A/D | 人物左右横移 | 旋转身体（速度可配置） |
| W/S | 沿镜头方向 | 沿身体方向 |
| 回中 | 不生效 | 生效（需开启，鼠标静止触发） |

## 安装

1. 从 [BepInEx Releases](https://github.com/BepInEx/BepInEx/releases) 下载 `BepInEx_win_x64_5.4.x`，
   解压到游戏根目录（与 `CRC 3D 3.exe` 同级）。启动游戏一次，确认根目录出现 `BepInEx` 文件夹。
2. 从 Releases 页面下载 `crc3d3-enhance-<版本>.zip`，**解压到游戏根目录并合并**。
   完成后应该长这样：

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

3. 启动游戏。日志在 `BepInEx\LogOutput.log`，应出现
   `CRC3D3 Enhance 0.7.0 loaded` 与 `[I18N] language=...`。
4. 默认按 **F12** 打开菜单。

安装包里只有这个插件目录，不会覆盖游戏的任何原始文件。

## 卸载

删除 `BepInEx/plugins/Crc3d3.Enhance/` 即可，游戏原始文件未改动。

## 已知问题与注意事项

- 游戏动画只有前进一套，没有侧移和后退动作：普通模式 A/D 横移、自由视角原地转身、S 后退都沿用前进动画（可用“后退速度”降低违和感）。
- 默认第一人称镜头位置跟随游戏原生头部骨骼，保留了走路/跑步的头部起伏（夜战固定机位除外）。
- 第一人称只在城市自由活动和夜战主阶段生效，剧情 ADV、拍照、小游戏、原生 `FPSCamera` 占用相机时自动退出；夜战需要手动按 V 进入，换体位期间保持不退出。
- 夜战中，第一人称激活期间鼠标操作由插件接管，退出后恢复。
- 本 MOD 不修改游戏存档和游戏 `config.cfg` ，只写自己的 `BepInEx\config\crc3d3.enhance.cfg`。

## 目录

```text
src\Crc3d3.Enhance\
  Plugin.cs                 入口/生命周期
  PluginInfo.cs             插件标识与版本（发版版本号的唯一来源）
  Config\ModConfig.cs       BepInEx 配置、语言判定与迁移
  I18n\                     Lang（语言判定）/ S（文案访问）/ StringTable（文案表）/ Reason（本地化原因）
  UI\                       IMGUI 框架、样式、页面
  UI\SettingsMenu.cs        设置菜单窗口
  Game\ViewRig.cs           镜头朝向与身体朝向的模型
  Game\MoveAdapter.cs       位移方向与转身
  Game\FirstPersonController.cs  第一人称会话、相机位姿、夜战固定机位
  Game\FovController.cs           主相机 FOV（系统基线 + 第三人称/第一人称偏移）的唯一写入点
  Game\RomanceViewRig.cs          夜战基准位姿与相对偏移模型
  Game\ProtagonistVisibility.cs   主角渲染器可见性的唯一写入点
  Game\GlobalStealthController.cs 全局主角隐身（H）
  Game\FpsDriver.cs         帧首推进（执行序 -10000）
  Patches\HarmonyPatches.cs Harmony 补丁
build\build.ps1             构建（-Pack 出 zip，-Deploy 部署到游戏）
build\package.py            发行包组装与源码一致性校验
tools\i18n_check.py         文案表校验
dist\                       构造产物（DLL 入库，供 CI 打包）
doc\                        项目文档
```

## 自行构建

需要 .NET SDK、游戏 `Managed` 目录和 BepInEx `core`、Python 3.10+（打包与校验用）：

```powershell
pwsh -NoProfile -File .\build\build.ps1 -GameDir '<游戏目录>'
```

产物：

- `src\Crc3d3.Enhance\bin\Release\Crc3d3.Enhance.dll`
- `dist\BepInEx\plugins\Crc3d3.Enhance\`（与发行包内容一致）

部署到游戏（游戏需先关闭）：

```powershell
pwsh -NoProfile -File .\build\build.ps1 -GameDir '<游戏目录>' -Deploy
```

打发行包：

```powershell
pwsh -NoProfile -File .\build\build.ps1 -GameDir '<游戏目录>' -Pack
# 产物：crc3d3-enhance-0.7.0.zip
```

## 许可

代码与文档以 MIT 发布，详见 [LICENSE](LICENSE)。

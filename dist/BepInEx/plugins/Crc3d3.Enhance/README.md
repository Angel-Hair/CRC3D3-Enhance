# CRC3D3 体验增强插件

[English](README.en.md) · **简体中文**

本MOD旨在为 《カスタムロマンスシティ3D3 / Custom Romance City 3D3》 提供帧率解锁、第一人称、自由视角等提高游戏体验的一系列功能。

## 适配版本

| 项 | 版本 | 相关 |
|---|---|---|
| 游戏 | CRC3D3（1.3.1） | [游戏更新补丁地址](https://crc3d3.jp/update/) |
| BepInEx | 5.4.23.2 起（更新的 5.4.x 均可） | [BepInEx Releases](https://github.com/BepInEx/BepInEx/releases) |
| 插件 | 0.4.0 | - |

## 功能简介

| 功能 | 简介 | 默认键 | 备注 |
|---|---|---|---|
| MOD界面 | 统一显示各项功能的配置菜单，以及管理快捷键 | F12 | - |
| 帧率解锁 | 解除游戏FPS限制 | 在MOD界面配置开启 | - |
| 第一人称 | 按键切换第一人称 | V | 自由活动和SEX生效，支持抱臂和拉手 |
| 自由视角 | 在第一人称模式下，将镜头与身体解耦，A/D 转身、W/S 沿身体前后 | B | 第一人称模式下生效 |

按键都可以在菜单的“快捷键”页修改。改键会保存到 `BepInEx\config\crc3d3.enhance.cfg`。

### 两种视角的操作差别

| 操作 | 普通模式 | 自由视角 |
|---|---|---|
| 鼠标 | 转镜头，移动时身体跟随 | 只转视线（受“左右限制”） |
| A/D | 横移 | 转身（速度可配置） |
| W/S | 沿镜头方向 | 沿身体方向，S 降速 |
| 回中 | 不生效 | 生效（需开启） |

## 界面语言

| 取值 | 行为 |
|---|---|
| 自动（默认） | 系统语言是中文（简体或繁体）时用简体中文，其它一律英文 |
| 简体中文 | 强制中文 |
| English | 强制英文 |

- 菜单「系统 → 语言」可即时切换，不用重启；也可以直接改配置里的 `[General] Language`。
- 目前只维护中文与英文两套文案。其它语言没有译文，按上面的规则回退到英文。
- 配置文件的注释按“首次生成时的语言”写入；切换语言后注释要等下次保存才会跟着变。
- **日志始终是英文**，方便搜索和排查。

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
   `CRC3D3 Enhance 0.4.0 loaded` 与 `[I18N] language=...`。
4. 默认按 **F12** 打开菜单。

安装包里只有这个插件目录，不会覆盖游戏的任何原始文件。

## 卸载

删除 `BepInEx/plugins/Crc3d3.Enhance/` 即可，游戏原始文件未改动。

## 已知问题与注意事项

- 游戏动画只有前进一套，没有侧移和后退动作：普通模式 A/D 横移、自由视角原地转身、S 后退都沿用前进动画（可用“后退速度”降低违和感）。
- 第一人称镜头位置始终跟随游戏原生头部骨骼，保留了走路/跑步的头部起伏。
- 第一人称只在城市自由活动和夜战主阶段生效，剧情 ADV、拍照、小游戏、原生 `FPSCamera` 占用相机时自动退出。
- 夜战中，第一人称激活期间鼠标操作由插件接管，退出后恢复。
- 切换界面语言后，菜单里**已经显示出来**的状态行要等下一次状态更新才会换语言；页面标题、设置项等即时生效。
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
  Game\FirstPersonController.cs  第一人称会话、相机位姿、隐藏与裁剪
  Game\FpsDriver.cs         帧首推进（执行序 -10000）
  Patches\HarmonyPatches.cs Harmony 补丁
build\build.ps1             构建（-Pack 出 zip，-Deploy 部署到游戏）
build\package.py            发行包组装与源码一致性校验
tools\i18n_check.py         文案表校验
dist\                       构造产物（DLL 入库，供 CI 打包）
doc\镜头与移动.md            镜头、朝向、移动的实现约定与公式
doc\开发笔记.md              逆向结论、踩坑记录、开发约定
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
# 产物：crc3d3-enhance-0.4.0.zip
```

注意：`dist\` 里的 DLL 会入库。CI 机器上没有游戏程序集，编不出 DLL，只能靠它打包；
所以改了 `src\` 必须重新构建并提交 `dist\`，否则 `python build\package.py --verify-source` 会报错。

## 许可

代码与文档以 MIT 发布，详见 [LICENSE](LICENSE)。

游戏本体及相关资源的权利归 KISS 所有；本仓库不包含任何游戏文件。
运行期依赖 BepInEx 5（LGPL-2.1）与 BepInEx 自带的 HarmonyX（MIT），均由使用者自行安装，本项目不分发。

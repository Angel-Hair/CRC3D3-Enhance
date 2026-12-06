# CRC3D3体验增强插件

面向 `CUSTOM ROMANCE CITY 3D3`（CRC 3D 3）的 BepInEx 5 插件，提供 IMGUI 设置菜单、帧率解锁，以及城市自由活动和夜战场景的第一人称。

## 安装

1. 确认游戏已安装 BepInEx 5（本机为 5.4.23.2，Unity 2022.3.62f2，Mono x64）。
2. 将 `dist\BepInEx\plugins\Crc3d3.ModMenu\Crc3d3.ModMenu.dll` 复制到游戏目录：
   `BepInEx\plugins\Crc3d3.ModMenu\Crc3d3.ModMenu.dll`
3. 启动游戏。日志在 `BepInEx\LogOutput.log`，应出现 `CRC3D3体验增强插件 0.1.2 loaded`。
4. 默认按 **F12** 打开菜单。

## 默认按键

| 功能 | 默认键 |
|---|---|
| 设置菜单 | F12 |
| 第一人称切换 | V |
| 自由转向（按住） | 鼠标左键 |

按键都可以在菜单的“快捷键”页修改。改键会保存到 `BepInEx\config\crc3d3.modmenu.cfg`。

## 功能

### 系统页

- MOD 总开关。
- 解除帧率限制：运行时关闭垂直同步，并设置 `Application.targetFrameRate`；最大帧率 0 表示不限制。
- 游戏设置重新应用后会自动重新覆盖帧率；关闭 MOD 或插件卸载时恢复游戏配置。
- 界面/字体缩放，当前 FPS 显示。

### 快捷键页

- 统一列出菜单、第一人称、自由转向三个快捷键。
- 支持键盘键、鼠标左/右/中键，以及 Ctrl/Alt/Shift 组合。
- 与游戏原生键冲突时给出提示；Esc 取消改键。

### 第一人称页

- 城市自由活动、夜战 Main 阶段可用。
- 正常态：镜头为主，身体每帧跟随镜头；WASD 按镜头方向移动。
- 按住自由转向键：身体冻结，镜头相对身体转动，前进方向锁定为进入自由转向前的身体方向（塔科夫式）。
- 左右限制在自由转向时、以及站定不动时生效（移动时身体跟随镜头，不受限）；上下限制只在自由转向时生效。可开启“完全自由转向”取消左右限制。
- 松开自由转向键后可选择等待一段时间自动回中，回中速度可调；关闭回中时镜头保持偏移，身体按当前方向移动。
- 镜头左右/上下/前后偏移。
- 镜头位置始终跟随游戏原生头部骨骼，保留走路/跑步的头部起伏。
- 隐藏头部 + 按肩线/颈部高度裁身体皮肤（默认 50%，裁到颈部；0%=胸口，100%=不裁）。
- FOV、鼠标灵敏度、近裁剪面。
- 夜战自动进入、夜战允许自由转向。
- 城市里的牵手、保臂（ArmLinking）状态也可以进入第一人称；此时保留原生牵手移动和身体转向，只接管镜头。

## 第一人称的边界

- **只接管城市自由活动和夜战主阶段**；剧情 ADV、拍照、小游戏、原生 `FPSCamera` 占用相机时自动退出。
- 夜战里如果男主被 `@CharaVisible man=0 false` 隐藏，或当前镜头没有男主模型，会安全回退原 `@RomanceCamera`，不会黑屏或卡镜头；男主重新可见后可再次进入。
- 夜战相机由 `@RomanceCamera` 控制。第一人称激活期间会临时屏蔽 `UltimateOrbitCamera` 的鼠标输入（中键/右键/滚轮），退出后恢复；不关闭轨道相机组件，避免退出时跳镜头。
- 夜战按住左键自由转向时会临时锁鼠标，并压制左键推进对话；此时用 Enter/Return 推进对话，松开左键后恢复左键原功能。
- 近裁剪：第一人称期间关闭 `CameraMain.isNearClipUpdateEnabled` 的动态 0.01/0.1 改写，改用配置值；退出恢复。
- 眼高：进入时采样，竖直方向做约 0.15s 指数平滑；大位移会重置。
- 身体跟随镜头时，A/D 是横向移动，游戏原生没有对应侧移动画，可能出现滑步；这是本 MOD 的已知取舍。

## 与其它 MOD

- 与 `CRC3D3.Cheat` 同时安装时，它的蹲下默认键也是 V，会与本 MOD 的第一人称切换冲突；请在快捷键页改键，或只保留一个第一人称 MOD。
- 与 MMDD 等接管主相机的 MOD 同时使用时，若对方每帧改写相机，可能出现镜头争夺；建议在夜战/城市第一人称时关闭对方的自由镜头。
- 本 MOD 不修改游戏存档和游戏 `config.cfg`；只写自己的 `BepInEx\config\crc3d3.modmenu.cfg`。

## 构建

需要 .NET SDK、游戏 `Managed` 目录和 BepInEx `core`：

```powershell
pwsh -NoProfile -File .\build\build.ps1 -GameDir 'D:\crc3d3'
```

产物：

- `src\Crc3d3.ModMenu\bin\Release\Crc3d3.ModMenu.dll`
- `dist\BepInEx\plugins\Crc3d3.ModMenu\Crc3d3.ModMenu.dll`

部署到游戏（游戏关闭时）：

```powershell
pwsh -NoProfile -File .\build\build.ps1 -GameDir 'D:\crc3d3' -Deploy
```

## 目录

```text
src\Crc3d3.ModMenu\
  Plugin.cs                 入口/生命周期
  Config\ModConfig.cs       BepInEx 配置
  UI\                       IMGUI 框架、样式、三个页面
  Game\                     第一人称、头部隐藏、帧率解锁、夜战探测
  Patches\HarmonyPatches.cs Harmony 补丁
build\build.ps1
dist\                       发布产物
.tmp\                       侦察/调试临时文件（不随插件发布）
```

## 版本基线

- 游戏：CRC 3D 3，Unity 2022.3.62f2，Mono x64
- 主程序集：5,091,328 字节，SHA-256 `3BD4DAFBC804C79A3BC6F7E24DED880761A9213BF6562C75B461A9CDF927A618`
- BepInEx：5.4.23.2
- 插件目标框架：`netstandard2.1`





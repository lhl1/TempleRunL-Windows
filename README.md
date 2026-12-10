# Temple Run — Windows Edition `v1.3.0`

**Author / 作者：** **LHL**  
**Repository：** [lhl1/TempleRunL-Windows](https://github.com/lhl1/TempleRunL-Windows)

基于原版 **Temple Run (`v1.6.1`, Unity 4.5.5f1 Mono)** 引擎、资产与逻辑构建的 **原生 64 位 Windows Direct3D 11 桌面移植版**——无需任何安卓模拟器，无需安装 Unity 编辑器，解压即可双击游玩，并融合 **Temple Run 中文版 (`v1.9.4`)** 本地化文本、美术图集与玩法机制，针对 Windows 桌面操作与功能做了全面重制与增强。

---

## 核心特性 / Features

- **真·原生 Windows Direct3D 11 运行**：完整保留原版 3D 跑酷场景、水面着色器与远景雾效（已通过 `D3Dcompiler_47.dll` 重编译为原生桌面 `vs_4_0`/`ps_4_0` 着色器）、原版音效、角色与商店系统。
- **菜单与游戏语言独立热切换 (`简体中文 ↔ English`)**：
  - **PC 设置菜单语言**（默认：**简体中文**）与 **游戏内语言**（默认：**原版英文 English**）完全解耦、互不影响，可在设置菜单「音频体验」分页分别切换为中文或英文。
  - 通过右上角快捷栏 **`[游戏:中文]` / `[游戏:EN]`** 随时一键热切换游戏内语言（含主菜单、道具商店、目标任务 36 项成就、数据统计、暂停、新手教程提示、死因彩蛋结算与局内里程碑提示），即时替换或还原高清中文字库（`tr_zh_font`）与汉化 UI 图集（`MainMenu2x`、`egUI_Buttons2x`、`Tutorial`、`InterfaceTexture2x`）。
- **移植 `v1.9.4` 中文版经典玩法与系统增强**：
  - **救我一次 (`Save Me!`)**：死亡触发 4.8 秒倒计时复活确认（含高精度 **Scarlett Fox** 立绘），按每日首次免费 / 消耗天使之翼 / 500-1000-2000 金币复活继续奔跑（单局最多 3 次，可在设置中开关）。
  - **赛道角色里程碑标牌**：跑酷途中预告并播报超越经典角色里程碑（`Guy Dangerous 500m`、`Scarlett Fox 1000m`、`Barry Bones 2000m`、`Karma Lee 3500m`、`Montana Smith 5000m`、`Francisco 7500m`、`Zack Wonder 10000m`）以及个人最佳纪录（可在设置中开关）。
  - **结算金币翻倍 (`x2`) & 每日神庙补给**：结算界面可将单局收获金币翻倍（每日 3 次），设置菜单「音频体验」分页新增「每日神庙补给」（每日免费领取 `+500 金币 +1 天使之翼`）。
  - **道具独立刷新开关**：可自由启用或屏蔽 **大金币 (Mega Coin)**、**吸金磁铁 (Coin Magnet)**、**隐身护盾 (Invisibility)**、**极速冲刺 (Boost)** 的赛道刷新概率。
- **专属 Windows 设置菜单 (`F1` / `Tab`)**：神庙金边石刻主题 6 分页桌面控制台：
  1. **显示与画质**：窗口化 / **无边框全屏** / 独占全屏（`F11` 或 `Alt+Enter` 秒切），竖屏经典 & 宽屏常用分辨率预设，**自适应宽屏（HUD 四角自动贴边）** vs **经典 9:16 黑边居中**，垂直同步（VSync）、帧率上限（30/60/120/144/无限）、MSAA（关/2x/4x/8x）、各向异性过滤、FOV 广角与 **窗口始终置顶**。
  2. **控制与按键（全新多列界面 + 4 套按键预设 + 分离转弯/倾斜）**：**默认开启鼠标左键滑屏手势**；**默认开启「左右转向与倾斜分离」**（`A/D` / `←/→` 转向、`Q/E` / `Z/X` 倾斜，也可切回经典合体模式）；提供 4 套一键键位预设、主/副按键多列表格与双列系统快捷键、右键一键清空按键、`Esc` 仅取消绑定不退出菜单，全模块卡片均附带 `[恢复默认]` 按钮。
  3. **音频与桌面体验 / v1.9.4**：音乐/音效音量双向同步、一键静音（`M`）、**切窗失焦自动暂停**、**后台静音**、跳过开场运镜、FPS/跑速 HUD 角标、底部键位提示条，以及 **v1.9.4 机制开关与每日神庙补给**。
  4. **便携 `saves\` 目录与槽位管理**：所有游戏进度与存档文件完全保存于 `dist\saves\`（不污染系统 `AppData`），支持自定义命名 **新建存档槽位**、**热加载切换槽位**、**删除指定槽位** 与 **删除/重置当前主存档**。
  5. **修改 / Mod 沙盒分页（默认全部关闭）**：无敌模式（含坠崖自动羽翼救援）、无限天使之翼、无绊倒硬直、自动转弯辅助、永久磁铁、空中二段跳、10x 金币倍率、全局时间流速（`0.25x–2x`）、奔跑速度倍率、即时道具触发、全角色解锁/满级商店、7 角色即时切换与隐藏结局彩蛋预览。
  6. **系统与重开控制**：支持 **从开头神庙动画重开 (`F5`)**、重播 8 秒航拍片头、快速重开本局 (`R`) 与带二次确认的安全退出。
- **全状态自由镜头 / 摄影模式 (`F2`)**：主菜单、神庙开场动画、跑酷、暂停或结算死亡任意时刻按 `F2` 冻结并脱离游戏视角：`WASD/QE/Space/C` 自由飞行、`Shift/Alt` 调速、左/右键拖拽或 `L` 锁定准星旋转视角、滚轮调速、`Ctrl+滚轮` 缩放 FOV、`T` 切换时间流速（冻结 / `0.25x` 慢放 / 实时）、`H` 隐藏 UI、`R` 复位、`F12` 截图。
- **防操作穿透**：通过 IL 拦截 NGUI `UICamera::Update` 与游戏输入，在开启设置菜单、Save Me! 弹窗、录键、自由镜头或悬停于右上角快捷栏时，点击、悬停、滚轮与按键绝不穿透至游戏底层。

---

## 快速开始 / Quick Start

1. 从 [Releases](https://github.com/lhl1/TempleRunL-Windows/releases) 下载最新便携压缩包并解压（或克隆本仓库运行 `dist\TempleRun.exe`）。
2. 双击 **`dist\TempleRun.exe`** 即可运行。
3. 配置文件 `TempleRunPC.ini`、存档文件夹 `saves\` 与截图文件夹 `Screenshots\` 均会自动生成于 `dist\` 同级目录，绿色便携。

---

## 操作说明 / Controls

| 操作 | 鼠标手势（默认开启） | 键盘快捷键 |
| --- | --- | --- |
| **跳跃** | 按住左键向上滑 | `W` / `↑` / `Space` |
| **滑铲** | 按住左键向下滑 | `S` / `↓` / `Ctrl` |
| **左/右转弯** | 按住左键左/右滑 | `A` / `D` 或 `←` / `→` |
| **直道左右倾斜** | 直道按住左键左/右拖 | `Q` / `E` 或 `Z` / `X`（默认与转向分离，可合体） |
| **天使之翼 / 复活** | 双击左键 或 点击右键 | `F` 或 双击 `Space` |
| **打开 PC 设置菜单** | 点击右上角 `⚙ 设置(F1)` | `F1` / `Tab` |
| **自由镜头 / 拍照模式** | 点击右上角 `📷 自由镜头(F2)` | `F2`（按 `F2` 或 `Esc` 退出） |
| **暂停 / 恢复** | 点击右下角暂停图标 | `Esc` / `P` |
| **快捷重开 / 开头动画重开** | 点击菜单对应按钮 | `R` / `F5` |
| **切换无边框全屏 / 窗口** | — | `F11` / `Alt+Enter` |
| **截图 / 全局静音** | — | `F12` / `M` |

---

## 界面预览 / Screenshots

| 默认组合：中文菜单 + 英文游戏 (`Language=zh`, `GameLanguage=en`) | 反向组合：英文菜单 + 中文游戏 (`Language=en`, `GameLanguage=zh`) |
| :---: | :---: |
| ![Default Menu ZH Game EN](docs/screenshots/01_default_menu_zh_game_en.png) | ![Menu EN Game ZH](docs/screenshots/03_menu_en_game_zh.png) |
| **中文菜单 + 中文游戏（一键切换）** | **设置菜单独立双语开关（菜单 / 游戏分开切换）** |
| ![Menu ZH Game ZH](docs/screenshots/02_menu_zh_game_zh.png) | ![PC Menu Dual Lang](docs/screenshots/04_pcmenu_dual_lang.png) |
| **中文道具商店（中文字体 + 描述全汉化）** | **1280x720 宽屏跑酷与角色里程碑提示** |
| ![Store ZH](docs/screenshots/02_store_zh.png) | ![Gameplay Milestone](docs/screenshots/04_gameplay_zh_milestone.png) |
| **全新多列按键预设界面（主/副键分列 + 分离转倾）** | **安全改键引导（Esc 仅取消改键不退菜单 + 右键清空）** |
| ![Controls MultiCol](docs/screenshots/02_tab1_controls_multicolumn.png) | ![Controls Rebinding](docs/screenshots/03_tab1_rebinding_active.png) |
| **`v1.9.4` 救我一次 (`Save Me!`) 复活弹窗** | **中文死亡结算与本局金币 `x2` 按钮** |
| ![Save Me ZH](docs/screenshots/05_saveme_zh.png) | ![EndGame x2](docs/screenshots/06_endgame_zh_x2.png) |

---

## 项目结构与二次构建 / Build Instructions

```text
TempleRun_PC/
├── dist/                      # 可直接分发的绿色运行目录（含 TempleRun.exe 与 TempleRun_Data/）
├── docs/screenshots/          # README 展示截图
├── tools/                     # PC 移植构建链与 C# Mod 源码
│   ├── build_localization.py  # 从中文版 v1.9.4 与微软雅黑生成双语字体与汉化图集
│   ├── build_pcmod.ps1        # 一键编译并注入 IL 挂钩脚本
│   ├── PatchManaged.cs        # Mono.Cecil IL 挂钩工具
│   ├── AndroidStubs.cs        # Android 平台缺失类型的托管桩
│   ├── TempleRunPCMod.cs      # Bootstrap 入口与 PCModHost 宿主
│   ├── d3d11_compiler.py      # 桌面端 DXBC 着色器编译辅助
│   ├── port_assets.py         # 原版 Unity 资产桌面化转换脚本
│   └── pcmod/                 # 模块化桌面适配源码
│       ├── PCConfig.cs
│       ├── PCLocale.cs
│       ├── GameLocalization.cs
│       ├── V194Features.cs
│       ├── Win32Window.cs
│       ├── DisplayAdapter.cs
│       ├── PCInputHandler.cs
│       ├── PCMenuTheme.cs
│       ├── PCMenuUI.cs
│       ├── SaveManager.cs
│       ├── FreeCameraController.cs
│       └── ModManager.cs
```

如需修改 `tools\TempleRunPCMod.cs` 或 `tools\pcmod\*.cs` 并重新生成：

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\build_pcmod.ps1
```

需要已安装的 .NET Framework (`v3.5\csc.exe` 与 `v4.0.30319\csc.exe`)，脚本会自动从 `tools\orig_managed\` 恢复原始 DLL 后重新编译并完成 IL 注入。

---

**Author: LHL** — Built for native Windows desktop play.

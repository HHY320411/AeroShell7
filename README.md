# AeroShell 7：在 Windows 11 上运行的 Windows 7 Aero 风格桌面壳

AeroShell 7 是 LunaShell XP 的 Windows 7 姊妹项目：沿用同一套 C# / WinForms 桌面接管、强屏蔽、安全恢复和内置应用逻辑，界面改为 **Windows 7 Aero** 风格。它运行在 Windows 11 桌面上，不运行在虚拟机里，也不需要替换系统文件或安装主题补丁。

**GitHub 仓库**：[HHY320411/AeroShell7](https://github.com/HHY320411/AeroShell7) · **下载**：[最新 Release](https://github.com/HHY320411/AeroShell7/releases/latest)（也可直接使用仓库中的 `dist/AeroShell7.exe`）

> **v1.0.1 原生分辨率修正（对应本机 2560×1600 / 175%）**：此前 exe manifest 声明 DPI 不感知，Windows 把 1463×914 的逻辑画面整体拉伸成 2560×1600，Aero 玻璃边线、标题文字和图标因此发糊。现已启用 Windows GDI Scaling，系统按原生 168 DPI 直接光栅化 GDI/GDI+ 文字与图形；布局仍按 96 DPI 逻辑尺寸、由 Windows 以 175% 呈现，实机像素密度与原版 100% 缩放一致。`--render-preview` 输出的 30 张预览同步改为真实 **2560×1600** 原生像素。

> **v1.0.2 细节修正**：任务栏任务按钮改用原生 **24px** 图标（不再把 16px 小图标放大发糊）；界面称谓统一成 Windows 7 的中文叫法——计算机、文档、图片、音乐、网络、最近使用的项目，移除 XP 时代的“我的电脑 / 我的文档 / 网上邻居”等旧称。

> **非微软官方软件。** “Windows 7”“Windows”及原版壁纸、Aero 图标等素材的知识产权属于 Microsoft。本项目是个人怀旧 / 界面研究性质的 fan project，不是 Windows 7 内核，也不包含 Windows 7 系统二进制。详见 [NOTICE.md](NOTICE.md) 与 [素材来源](assets/aero/ASSET_SOURCES.md)。

![AeroShell 7 桌面与开始菜单](docs/screenshots/01-desktop-start-menu.png)

## 这一版的 Windows 7 风格

- **Aero 玻璃窗口**：蓝灰色玻璃感边框、亮面标题栏、深色标题文字、加大的 Aero 最小化 / 最大化 / 关闭按钮；所有内置窗口和对话框使用同一套自绘框架。
- **Windows 7 Superbar**：40px 高的蓝灰玻璃任务栏、圆形 Start Orb、宽大的玻璃任务按钮、带玻璃高亮的托盘、右上收起箭头、通知区域和右侧“显示桌面”玻璃条。
- **Windows 7 开始菜单**：左侧白色程序列（固定程序、最近使用、所有程序）、右侧半透明蓝色用户链接列（头像、我的文档 / 图片 / 音乐 / 计算机 / 控制面板等）、底部深色玻璃页脚、搜索框和 Aero 关机按钮。
- **原版 Windows 7 壁纸**：默认 `Harmony`（Windows 7 默认蓝色 Windows 光束壁纸）、`冰川曙光` 与 `湖光山色`，素材取自 `bartekl1/windows-ui-assets` 的 Windows 7 原版壁纸。
- **原版 Windows 7 shell 图标**：桌面、开始菜单、资源管理器、控制面板和对话框使用从 Windows 7 `shell32.dll` 提取的 16/32/48 图标（我的电脑、文档、图片、音乐、文件夹、磁盘、控制面板、回收站、搜索、帮助、运行、IE、声音、网络、打印机等）。
- **字体与控件**：UI 使用微软雅黑 / Segoe UI，Aero 化按钮、菜单、标签、编辑框与输入/消息框；保留记事本、计算器、图片查看器、搜索、运行、显示属性、系统属性、日期和时间、帮助和支持等内置程序。

更多截图：

| 资源管理器 | 计算器 |
| --- | --- |
| ![资源管理器](docs/screenshots/02-explorer-mycomputer.png) | ![计算器](docs/screenshots/05-calculator.png) |

| 显示属性 | Windows 安全中心 |
| --- | --- |
| ![显示属性](docs/screenshots/06-display-properties.png) | ![安全中心](docs/screenshots/07-security-center.png) |

| 声音和音频设备 属性 | 注销 Windows |
| --- | --- |
| ![声音](docs/screenshots/08-sound-audio-devices.png) | ![注销](docs/screenshots/09-logoff.png) |

控制面板（Windows 7 图标）：

![控制面板](docs/screenshots/10-control-panel.png)

> 截图由内置离屏预览器 `--render-preview <目录>` 使用真实绘制代码生成。预览器不模拟任务栏按钮，所以预览中的任务栏只显示 Start Orb、托盘和时钟。

## 运行

- 系统：Windows 11 x64，.NET Framework 4.x（Windows 自带），无需管理员权限。
- 双击 [启动AeroShell7.cmd](启动AeroShell7.cmd)，或直接运行 `dist\AeroShell7.exe`。首次可加 `--no-welcome` 跳过欢迎气泡。
- 返回 Windows 11：按 `Ctrl+Alt+Q`（被占用时为备用 `Ctrl+Alt+Shift+Q`）。这会恢复 Win11 任务栏、工作区与外部窗口，AeroShell 7 仍在托盘驻留。
- 真正退出：托盘图标右键 →“退出 AeroShell 7”，或在开始菜单关机对话框选择退出外壳。
- 强制恢复：运行 [恢复Windows11.cmd](恢复Windows11.cmd)，或执行 `dist\AeroShell7.exe --restore-windows11`。恢复工具与脚本见 [tools/restore-windows11.ps1](tools/restore-windows11.ps1)。

AeroShell 7 与 LunaShell XP 使用不同的进程名、互斥体、事件名和设置目录（`%APPDATA%\AeroShell7`）；**不要同时运行两套桌面接管壳**。

## 操作与接管逻辑（与 XP 版相同）

| 操作 | 结果 |
| --- | --- |
| `Ctrl+Alt+Q` / `Ctrl+Alt+Shift+Q` | 返回 Windows 11 桌面；再次按热键回到 AeroShell 7 |
| `Win` / 单击 Start Orb | 打开或关闭 Windows 7 开始菜单 |
| `Win+E` | 打开“计算机”资源管理器 |
| `Win+D` | 显示桌面（切换所有窗口最小化/还原） |
| `Win+R` | 打开 AeroShell 7“运行” |
| `Win+F` / `Win+S` / `Win+Q` | 打开内置搜索 |
| `Win+I` / `Win+P` | 打开“显示 属性” |
| `Win+A` | 打开“控制面板” |
| `Win+X` | 打开“系统 属性” |
| `Win+Tab` / `Alt+Tab` / `Shift+Alt+Tab` | 只在内置窗口间切换；不显示 Windows 11 任务视图或 Alt+Tab |
| 其他 `Win+…` | 被吞掉，不弹出 Win11 界面 |

- **Win11 任务栏真正隐藏**：激活时 `Shell_TrayWnd` / 副任务栏通过 `SW_HIDE` 隐藏；40px 的 Aero 任务栏加上方壁纸衣领覆盖 Win11 的 48px 任务栏区域。失活、退出、`--restore-windows11`、进程退出兜底时恢复。
- **Win11 现代外壳屏蔽**：`SystemSettings`（设置）、`StartMenuExperienceHost`、`SearchHost` / `SearchApp`、`ShellExperienceHost`、`Widgets` / `WidgetsBoard`、Explorer 的 XAML 宿主窗口等被运行时屏蔽；不卸载 AppX、不停服务、不改注册表策略。
- **设置重定向**：`ms-settings:display` / 投影 → 显示属性；日期时间 / 区域 / 语言 → 日期和时间；关于 / 系统 / 更新 / 恢复 → 系统属性；`ms-settings:sound` / `audio` / `volume` / `speech` / `voice`、`mmsys.cpl`、`sndvol(.exe)` → 声音和音频设备 属性；`windowsdefender:`、`ms-settings:windowsdefender`、`wscui.cpl` → Windows 安全中心；其余 → 控制面板。控制面板中的 Internet 选项、添加/删除程序、用户账户、打印机、网络连接等仍使用 Windows 7 风格提示页说明由 Windows 11 管理。
- **安全中心（只读接管）**：Windows 7 风格“Windows 安全中心”窗口展示防火墙 / 自动更新 / 病毒防护，并明确写“由 Windows 11 管理”。不停止/修改 Defender、防火墙、Windows 更新、账户或 UAC。外部启动的 UWP Windows Security 窗口只通过 `WM_CLOSE` 关闭并转到内置安全中心；点击“返回 Windows 11 并打开安全中心…”会恢复 Win11 并打开真正的 Windows Security。
- **声音和音频设备 属性**：五个选项卡（音量 / 声音 / 音频 / 语音 / 硬件）。音量页通过 Core Audio API 实际调整当前默认播放设备的音量与静音；确定保留、取消/关闭恢复打开前的状态、应用更新基线。其余页为只读；外部 `mmsys.cpl` 的旧版 Sound 窗口会被优雅关闭并重定向，不结束音频服务。
- **注销**：开始菜单“注销”打开 Windows 7 风格的注销选择框。“切换用户”返回 Win11 桌面；“注销”经警告确认、检查内置记事本未保存内容、显示约 0.9 秒“正在注销…”过渡画面，关闭过渡画面后才调用标准 `ExitWindowsEx(EWX_LOGOFF)`，不使用强制标志。Windows 11 的登录界面、账户、UAC 和锁屏不被替换或修改；其他应用取消注销时会恢复并提示。

> 这是一套**运行时、可逆的 UI 接管**：不修改注册表策略、不停止 Windows 服务、不删除系统文件。极端情况下在接管期间强杀进程后 Win11 任务栏可能仍处于隐藏状态，运行 `恢复Windows11.cmd` 即可修复。

## 构建

需要 Windows 自带的 .NET Framework 4.x C# 编译器；不需要 Visual Studio 或网络。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

输出：`dist\AeroShell7.exe`（自包含嵌入素材，约 5 MB）。开发/文档辅助参数：

```powershell
dist\AeroShell7.exe --render-preview .\preview   # 生成 30 张离屏预览
dist\AeroShell7.exe --restore-windows11           # 退出并恢复 Win11 任务栏/工作区
```

## 文件结构

- `src\`：C# 源码（AeroShell7 命名空间），窗口框架、主题、任务栏、开始菜单、内置应用、Core Audio、安全/声音/注销实现在其中。
- `assets\aero\`：Windows 7 壁纸、原版 shell 图标与第三方 XP 风格重绘应用图标。
- `dist\AeroShell7.exe`：构建产物。
- `docs\screenshots\`：README 截图。
- `tools\restore-windows11.ps1`：无界面恢复工具。
- `LICENSE`：MIT（仅源代码）；`NOTICE.md`、`assets/aero/ASSET_SOURCES.md`：美术素材与商标声明。

## 与原版 Windows 7 的差异和已知限制

- 这是 **Aero 风格桌面壳**，不是 Windows 7 的完整复刻：没有真实 DWM 玻璃模糊（玻璃效果用 GDI+ 多层渐变模拟）、没有 Windows 7 的登录界面、Aero Peek/Flip 3D、Jump Lists、库/家庭组、驱动模型、DirectX、系统还原等。
- 内置资源管理器、控制面板与对话框保留本外壳自己的轻量实现，布局与功能流程按 Windows 7 风格重做，但不是 Windows 7 Explorer 的逐像素复制；部分窗口内部（如搜索/属性页）的配色与控件仍较简化。
- 图标包含 Windows 7 原版 `shell32.dll` 提取图标与 holylance98/WinXpIcons 的第三方 XP 风格重绘图标；并非所有图标都是 Windows 7 原版。
- 安全中心是只读入口，真正的安全开关仍由 Windows 11 安全中心管理；声音对话框只调整当前默认播放设备的音量/静音，不管理驱动与设备分配；注销后的登录界面为 Windows 11。
- 任务栏/开始菜单的部分内容（例如 Jump List、钉选排序、托盘全部后台图标、Aero Peek 缩略图）未完整实现。
- 实机自动测试覆盖了截图预览、启动/恢复、外壳隐藏、安全/声音重定向、音频真实读改写回与注销选择框；**为避免结束当前测试会话，没有自动触发最终真实注销**。

## 素材与许可

- 源代码：MIT License（见 [LICENSE](LICENSE)）。
- Windows 7 壁纸与 shell 图标、Windows 旗帜：Microsoft 美术/商标素材，仅用于个人怀旧与界面研究，**不在 MIT 许可内**；来源与资源编号见 [ASSET_SOURCES.md](assets/aero/ASSET_SOURCES.md)。
- 部分应用与安全/声音/注销图标为 `holylance98/WinXpIcons` 的第三方 XP 风格重绘；同样不属于 MIT 授权；详见 [NOTICE.md](NOTICE.md)。
- 本项目与 Microsoft Corporation 无关联、未获其背书。Windows 及 Windows 7 是 Microsoft 的商标。

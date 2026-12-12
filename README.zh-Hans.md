<h1><img src=".github/assets/icon.png" width="64" height="64" alt="" align="absmiddle"> EdgeStripControl for Corsair XENEON EDGE</h1>

**非官方 · 绿色软件 · 免安装 · 约 800 KB**

[English](README.md) | [繁體中文](README.zh-Hant.md) | **简体中文** | [日本語](README.ja.md) | [한국어](README.ko.md)

无需 iCUE 即可控制 Corsair XENEON EDGE 屏幕的 Windows 系统托盘小工具。
这是独立的社区项目，并非由 Corsair 制作或认可。

[![Latest release](https://img.shields.io/github/v/release/abitcrazylabs/edge-strip-control?include_prereleases&sort=semver)](https://github.com/abitcrazylabs/edge-strip-control/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![CI](https://github.com/abitcrazylabs/edge-strip-control/actions/workflows/ci.yml/badge.svg)](https://github.com/abitcrazylabs/edge-strip-control/actions/workflows/ci.yml)
[![OpenSSF Best Practices](https://www.bestpractices.dev/projects/18061/badge)](https://www.bestpractices.dev/projects/18061)

- **绿色软件**：免安装、无需管理员权限、没有后台服务。只有两个文件，合计约 800 KB；如需移除，删除程序文件夹和设置即可（见下方“移除”）。
- **完全不联网**：没有遥测，也不会自动更新。
- **免费、开源**（MIT）：无需账号。

<p>
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset=".github/assets/main-display-dark.png">
    <img src=".github/assets/main-display-light.png" width="400" align="top" alt="Display">
  </picture>
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset=".github/assets/main-settings-dark.png">
    <img src=".github/assets/main-settings-light.png" width="400" align="top" alt="Settings">
  </picture>
</p>

## 兼容性

**仅支持** Corsair XENEON EDGE（14.5 英寸触摸屏，USB ID `1B1C:1D0D`）。不支持其他显示器或 Corsair 的其他产品，程序会忽略它们。

## 功能

- **屏幕开／关**：可在系统托盘菜单或主窗口中操作。
- **亮度、对比度、背光和 RGB 色彩**滑块。
- **预设**：8 个内置预设、最多 20 个自定义预设，以及“我的初始值”（屏幕连接时读取到的数值）。
- **触摸手势关闭屏幕**（可关闭）：默认在 XENEON EDGE 上五指向下滑动；可选择 3–5 指和方向。只使用 XENEON EDGE 本身的触摸屏，也只关闭被触摸的那一台。
- **触摸映射检查**：XENEON EDGE 的触摸被映射到其他显示器时会提示，并可一键打开 Windows 的触摸映射工具。
- **托盘图标显示状态**：已连接、屏幕关闭、连接中、未连接、错误；根据任务栏深浅自动切换颜色。
- **应用方式**：手动应用（默认），或在 1、2、3 秒后自动应用。
- **开机时启动**（可选，默认关闭）。
- **支持睡眠和休眠**：电脑唤醒后重新连接并读取当前数值，不会自行更改屏幕设置。
- **浅色、深色或跟随系统**；文字大小小／中／大；按各显示器的 DPI 显示。
- **5 种语言**：English、繁體中文、简体中文、日本語、한국어。欢迎通过 Issue 反馈翻译修正。

<!-- Screenshots will be added before the first release. -->

## 下载与运行

**官方下载来源**：唯一的官方来源是本仓库（`abitcrazylabs/edge-strip-control`）的 [Releases 页面](https://github.com/abitcrazylabs/edge-strip-control/releases)。其他网站的文件、转载或修改版（fork）并非 ABITCRAZY LABS 制作或检查，可能含有病毒或木马等恶意程序；从其他来源获取的版本，作者概不负责。运行前请务必验证下载文件（见下方“验证下载文件”）。

1. 从 [Releases](https://github.com/abitcrazylabs/edge-strip-control/releases) 下载 `EdgeStripControl-<版本>.zip`。
2. 可选：验证下载文件（见下方“验证下载文件”）。
3. 将 zip 解压到任意文件夹，例如 `C:\Tools\EdgeStripControl`。
   **两个文件**必须放在同一个文件夹：
   - `EdgeStripControl.exe`
   - `EdgeStripControl.exe.config`（使高 DPI 显示器上的文字清晰；缺少时程序会自动补回）
4. 运行 `EdgeStripControl.exe`，程序会出现在系统托盘。左键单击图标打开主窗口，右键打开菜单。

**Windows SmartScreen**：RC（候选版）尚未进行代码签名，Windows 可能显示“Windows 已保护你的电脑”。请单击“更多信息”，再单击“仍要运行”。计划从 1.0.0 版开始签名。

**更新**：在托盘菜单或“关于”中单击“检查更新”，只会用浏览器打开 Releases 页面。下载新的 zip，替换两个文件即可。

**移除**：先在“设置”中关闭“开机时启动”，从托盘菜单退出程序，再删除程序文件夹和 `%APPDATA%\EdgeStripControl`。

## 系统要求

- Windows 11（已测试）。Windows 10（1903 或更高版本）应可使用但未经测试，遇到问题欢迎反馈。
- 通过 USB 连接的 Corsair XENEON EDGE
- **屏幕开／关**：需通过 HDMI 或 USB-C（DisplayPort）连接视频，并可使用 DDC/CI；否则其他功能仍可使用。
- 无需安装任何组件：.NET Framework 4.8 是 Windows 内置的。

## 安全与隐私

| | |
|---|---|
| **不联网** | 程序中没有任何网络代码；网络 API 在构建时即被禁止，一旦使用就会构建失败。“检查更新”只会用浏览器打开 Releases 页面。 |
| **不收集个人信息** | 不收集、不发送任何数据。不保存序列号，只在本机保留不可还原的哈希值，用于区分不同的屏幕。 |
| **数据集中一处** | 设置和错误日志都在 `%APPDATA%\EdgeStripControl\`。错误日志默认开启，只记录意外错误，只保留当天（最多 1,000 行），并隐藏路径和序列号。 |
| **普通用户权限** | 无需管理员权限，不写入 `HKLM`。唯一的注册表写入是 `HKCU` 下的“开机时启动”，且只在你切换该设置时进行。 |
| **运行时没有第三方代码** | 只使用 .NET Framework 和 Windows 内置 API；没有插件、脚本，也不会在运行时加载代码。 |
| **硬件安全** | 只发送许可列表中的屏幕指令，并检查数值范围；绝不实现固件更新和恢复出厂设置。只在屏幕连接或电脑唤醒时读取数值，只有你更改设置时才写入。 |
| **每次构建都检查** | 禁用 API 分析器、.NET 安全分析器（警告视为错误）、软件包漏洞检查和密钥扫描；本仓库也运行 CodeQL 代码扫描。 |

报告安全问题的方式请见 [SECURITY.md](SECURITY.md)（英文）。

### 验证下载文件

每个版本都由本仓库的 GitHub Actions 构建。Release 页面会列出 zip 的 **SHA-256** 和 **VirusTotal** 扫描报告。

在 PowerShell 中检查 SHA-256：

```powershell
Get-FileHash .\EdgeStripControl-<版本>.zip -Algorithm SHA256
```

使用 [GitHub CLI](https://cli.github.com/) 检查构建来源证明（证明 zip 由本仓库的 workflow 构建）：

```powershell
gh attestation verify .\EdgeStripControl-<版本>.zip --repo abitcrazylabs/edge-strip-control
```

## Code signing policy

代码签名政策（英文）请见 [README.md](README.md#code-signing-policy)。

## iCUE

EdgeStripControl 提供基本的屏幕控制，让你无需 iCUE 也能使用 XENEON EDGE。与 iCUE 同时运行的情况尚未测试；两个程序同时控制同一台屏幕时，可能会相互影响。EdgeStripControl 无法访问屏幕时，会检查 iCUE 是否正在运行，并建议先退出 iCUE 再重试；它不会自行关闭 iCUE。

## 一次控制一台 XENEON EDGE

程序在设计上支持多台 XENEON EDGE，但目前**只控制一台**。连接多台时，只控制第一台（#1），并提示其他台未受控制。完成第二台的实机测试后，才会开放多台功能。

## 故障排除

- **托盘图标显示“未连接”**：请检查 USB 线。屏幕接上后程序会自动连接；显示“设备错误”时，请在托盘菜单中单击“重试连接”。
- **无法使用屏幕开／关**：当前的视频连接无法使用 DDC/CI。请确认视频线（HDMI，或支持 DisplayPort 的 USB-C）已连接。
- **触摸跑到其他显示器**：打开“设置”，在“触摸映射”旁单击“调整…”。
- **报告问题时的诊断信息**：打开“关于”并按 <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>`</kbd>，主窗口会出现只读的“诊断”选项卡。它不会发送任何数据；你可以把显示的内容附在 Issue 中。

## 支持

EdgeStripControl 是利用业余时间维护的免费开源项目，按“现状”提供，不提供任何形式的保证（见 [MIT 许可](LICENSE)）。

- 欢迎通过 [Issues](https://github.com/abitcrazylabs/edge-strip-control/issues) 报告错误；修复会尽力处理，但不保证回复时间。
- 功能建议可能会被考虑，但不承诺一定实现。
- 不提供官方或个人支持。Corsair 不支持本程序，请勿就本程序联系 Corsair。

## 版本记录

请见 [CHANGELOG.md](CHANGELOG.md)（英文）。

## 致谢

感谢以下 MIT 许可的项目记录了 XENEON EDGE 的通信方式：

- [Corsair-Labs/XENEON-EDGE-Tuner-Console](https://github.com/Corsair-Labs/XENEON-EDGE-Tuner-Console)
- [lunetics/corsair-xeneon-edge-ctl](https://github.com/lunetics/corsair-xeneon-edge-ctl)

EdgeStripControl 完全重新编写，不含这些项目的代码。

## 许可

[MIT](LICENSE) © ABITCRAZY LABS

## 免责声明

这是非官方的社区项目，与 Corsair 没有关联，也未获得 Corsair 的认可或支持。
CORSAIR、iCUE 和 XENEON 是 CORSAIR MEMORY, Inc. 的商标。使用风险自负。作者不对你的硬件、数据或系统的任何损害负责。他人分发的修改版或副本同样适用本声明。

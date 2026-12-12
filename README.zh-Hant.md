<h1><img src=".github/assets/icon.png" width="64" height="64" alt="" align="absmiddle"> EdgeStripControl for Corsair XENEON EDGE</h1>

**非官方 · 綠色軟體 · 免安裝 · 約 800 KB**

[English](README.md) | **繁體中文** | [简体中文](README.zh-Hans.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

不需要 iCUE，就能控制 Corsair XENEON EDGE 螢幕的 Windows 系統列小工具。
這是獨立的社群專案，並非 Corsair 製作或認可。

[![Latest release](https://img.shields.io/github/v/release/abitcrazylabs/edge-strip-control?include_prereleases&sort=semver)](https://github.com/abitcrazylabs/edge-strip-control/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![CI](https://github.com/abitcrazylabs/edge-strip-control/actions/workflows/ci.yml/badge.svg)](https://github.com/abitcrazylabs/edge-strip-control/actions/workflows/ci.yml)
[![OpenSSF Best Practices](https://www.bestpractices.dev/projects/18061/badge)](https://www.bestpractices.dev/projects/18061)

- **綠色軟體**：免安裝、不需要系統管理員權限、沒有背景服務。只有兩個檔案，合計約 800 KB；要移除時，刪除程式資料夾與設定即可（見下方「移除」）。
- **完全不連網**：沒有遙測，也不會自動更新。
- **免費、開放原始碼**（MIT）：不需要帳號。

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

## 相容性

**只支援** Corsair XENEON EDGE（14.5 吋觸控螢幕，USB ID `1B1C:1D0D`）。不支援其他螢幕或 Corsair 的其他產品，程式會略過它們。

## 功能

- **螢幕開／關**：可從系統列選單或主視窗操作。
- **亮度、對比、背光與 RGB 色彩**滑桿。
- **範本**：8 個內建範本、最多 20 個自訂範本，以及「我的初始值」（螢幕連線時讀到的數值）。
- **觸控手勢關閉螢幕**（可關閉）：預設在 XENEON EDGE 上五指向下滑；可選 3–5 指與方向。只使用 XENEON EDGE 本身的觸控螢幕，也只關閉被觸控的那一台。
- **觸控對應檢查**：XENEON EDGE 的觸控被對應到其他螢幕時會提示，並可一鍵開啟 Windows 的觸控對應工具。
- **系統列圖示顯示狀態**：已連線、螢幕關閉、連線中、找不到裝置、錯誤；依工作列深淺自動切換顏色。
- **套用方式**：手動套用（預設），或在 1、2、3 秒後自動套用。
- **開機時啟動**（可選，預設關閉）。
- **支援睡眠與休眠**：電腦喚醒後重新連線並讀取目前數值，不會自行更改螢幕設定。
- **淺色、深色或依系統**；文字大小小／中／大；依各螢幕的 DPI 顯示。
- **5 種語言**：English、繁體中文、简体中文、日本語、한국어。歡迎透過 Issue 回報翻譯修正。

<!-- Screenshots will be added before the first release. -->

## 下載與執行

**官方下載來源**：唯一的官方來源是本 repo（`abitcrazylabs/edge-strip-control`）的 [Releases 頁面](https://github.com/abitcrazylabs/edge-strip-control/releases)。其他網站的檔案、轉載或修改版（fork）並非 ABITCRAZY LABS 製作或檢查，可能含有病毒或木馬等惡意程式；從其他來源取得的版本，作者一概不負責。執行前請務必驗證下載檔（見下方「驗證下載檔」）。

1. 從 [Releases](https://github.com/abitcrazylabs/edge-strip-control/releases) 下載 `EdgeStripControl-<版本>.zip`。
2. 可選：驗證下載檔（見下方「驗證下載檔」）。
3. 把 zip 解壓縮到任一資料夾，例如 `C:\Tools\EdgeStripControl`。
   **兩個檔案**要放在同一個資料夾：
   - `EdgeStripControl.exe`
   - `EdgeStripControl.exe.config`（讓高 DPI 螢幕上的文字清晰；缺少時程式會自動補回）
4. 執行 `EdgeStripControl.exe`，程式會出現在系統列。左鍵按圖示開啟主視窗，右鍵開啟選單。

**Windows SmartScreen**：RC（候選版）尚未進行程式碼簽章，Windows 可能顯示「Windows 已保護您的電腦」。請按「其他資訊」，再按「仍要執行」。預計從 1.0.0 版開始簽章。

**更新**：在系統列選單或「關於」按「檢查更新」，只會用瀏覽器開啟 Releases 頁面。下載新的 zip，取代兩個檔案即可。

**移除**：先在「設定」關閉「開機時啟動」，從系統列選單結束程式，再刪除程式資料夾與 `%APPDATA%\EdgeStripControl`。

## 系統需求

- Windows 11（已測試）。Windows 10（1903 以上）應可使用但未實測，遇到問題歡迎回報。
- 以 USB 連接的 Corsair XENEON EDGE
- **螢幕開／關**：需以 HDMI 或 USB-C（DisplayPort）連接影像，且可使用 DDC/CI；沒有時其他功能仍可使用。
- 不需要安裝任何東西：.NET Framework 4.8 是 Windows 內建的。

## 安全與隱私

| | |
|---|---|
| **不連網** | 程式內沒有任何網路程式碼；網路 API 在建置時就被禁止，使用即建置失敗。「檢查更新」只會用瀏覽器開啟 Releases 頁面。 |
| **不收集個資** | 不收集、不傳送任何資料。不儲存序號，只在本機保留無法還原的雜湊值，用來分辨不同台螢幕。 |
| **資料集中一處** | 設定與錯誤記錄都在 `%APPDATA%\EdgeStripControl\`。錯誤記錄預設開啟，只記錄未預期的錯誤，只保留當天（最多 1,000 行），並遮罩路徑與序號。 |
| **一般使用者權限** | 不需要系統管理員權限，不寫入 `HKLM`。唯一的登錄檔寫入是 `HKCU` 下的「開機時啟動」，而且只在你開關這個設定時。 |
| **執行時沒有第三方程式碼** | 只使用 .NET Framework 與 Windows 內建 API；沒有外掛、腳本，也不會在執行時載入程式碼。 |
| **硬體安全** | 只送出核准清單內的螢幕指令，並檢查數值範圍；永不實作韌體更新與原廠重設。只在螢幕連線或電腦喚醒時讀取數值，只有你變更設定時才寫入。 |
| **每次建置都檢查** | 禁用 API 分析器、.NET 安全分析器（警告視為錯誤）、套件漏洞檢查與機密掃描；本 repo 也執行 CodeQL 程式碼掃描。 |

回報安全問題的方式請見 [SECURITY.md](SECURITY.md)（英文）。

### 驗證下載檔

每個版本都由本 repo 的 GitHub Actions 建置。Release 頁面會列出 zip 的 **SHA-256** 與 **VirusTotal** 掃描報告。

在 PowerShell 檢查 SHA-256：

```powershell
Get-FileHash .\EdgeStripControl-<版本>.zip -Algorithm SHA256
```

用 [GitHub CLI](https://cli.github.com/) 檢查建置來源證明（證明 zip 由本 repo 的 workflow 建置）：

```powershell
gh attestation verify .\EdgeStripControl-<版本>.zip --repo abitcrazylabs/edge-strip-control
```

## Code signing policy

程式碼簽章政策（英文）請見 [README.md](README.md#code-signing-policy)。

## iCUE

EdgeStripControl 提供基本的螢幕控制，讓你不需要 iCUE 也能使用 XENEON EDGE。與 iCUE 同時執行的情況尚未測試；兩個程式同時控制同一台螢幕時，可能互相影響。EdgeStripControl 無法存取螢幕時，會檢查 iCUE 是否正在執行，並建議先結束 iCUE 再重試；它不會自行關閉 iCUE。

## 一次控制一台 XENEON EDGE

程式設計上支援多台 XENEON EDGE，但目前**只控制一台**。連接多台時，只控制第一台（#1），並提示其他台未受控制。完成第二台的實機測試後，才會開放多台功能。

## 疑難排解

- **系統列圖示顯示「未連接」**：請檢查 USB 線。螢幕接上後程式會自動連線；顯示「裝置錯誤」時，請在系統列選單按「重試連線」。
- **無法使用螢幕開／關**：目前的影像連接無法使用 DDC/CI。請確認影像線（HDMI，或支援 DisplayPort 的 USB-C）已連接。
- **觸控跑到其他螢幕**：開啟「設定」，在「觸控對應」旁按「調整…」。
- **回報問題時的診斷資訊**：開啟「關於」並按 <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>`</kbd>，主視窗會出現唯讀的「診斷」分頁。它不會傳送任何資料；你可以把顯示的內容附在 Issue 中。

## 支援

EdgeStripControl 是利用業餘時間維護的免費開源專案，依「現狀」提供，不提供任何形式的保證（見 [MIT 授權](LICENSE)）。

- 歡迎透過 [Issues](https://github.com/abitcrazylabs/edge-strip-control/issues) 回報錯誤；修正會盡力處理，但不保證回覆時間。
- 功能建議可能會納入考量，但不承諾一定實作。
- 不提供官方或個人支援。Corsair 不支援本程式，請勿就本程式聯絡 Corsair。

## 版本紀錄

請見 [CHANGELOG.md](CHANGELOG.md)（英文）。

## 致謝

感謝以下 MIT 授權的專案記錄了 XENEON EDGE 的通訊方式：

- [Corsair-Labs/XENEON-EDGE-Tuner-Console](https://github.com/Corsair-Labs/XENEON-EDGE-Tuner-Console)
- [lunetics/corsair-xeneon-edge-ctl](https://github.com/lunetics/corsair-xeneon-edge-ctl)

EdgeStripControl 完全重新撰寫，不含這些專案的程式碼。

## 授權

[MIT](LICENSE) © ABITCRAZY LABS

## 免責聲明

這是非官方的社群專案，與 Corsair 沒有關聯，也未獲 Corsair 認可或支援。
CORSAIR、iCUE 與 XENEON 是 CORSAIR MEMORY, Inc. 的商標。使用風險自負。作者不對你的硬體、資料或系統的任何損害負責。他人散布的修改版或複本同樣適用本聲明。

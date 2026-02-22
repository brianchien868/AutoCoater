# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 專案概述

AutoCoater (LP-1300EBA) 是一套 **WPF 桌面應用程式**，用於自動化薄膜鍍膜沉積監控。透過 PLC 控制鍍膜設備、石英晶體振盪器 (Xtal) 頻率監測膜厚、以及離子源管理。專案使用 **C# / .NET Framework 4.8** 開發，目標平台為 **x86（32 位元）**（硬體驅動 DLL 的限制）。

## 建置與執行

- **IDE**: Visual Studio 2022 (v17+)
- **方案檔**: `AutoCoater/AutoCoater.sln`
- **主專案**: `AutoCoater/Auto/Auto.csproj`
- **CLI 建置**: `msbuild AutoCoater\AutoCoater.sln /p:Configuration=Release /p:Platform="Any CPU"`
- **NuGet 還原**: `nuget restore AutoCoater\AutoCoater.sln`
- **Debug 輸出**: `AutoCoater/Auto/bin/Debug/`
- **Release 輸出**: `Bin/`（專案目錄上兩層）
- **安裝程式專案**: `AutoMonitoringSystem LP-1006`（Visual Studio 部署專案 `.vdproj`）

無正式測試框架。測試透過應用程式 Test 選單中的內建測試視窗（XtalTest、PLCTest）進行。

## 架構

### 方案結構

```
AutoCoater/Auto/          # 主 WPF 應用程式（進入點：App.xaml）
CoaterLib/                 # 鍍膜硬體函式庫（Coater.dll, Plot.dll）
XtalLib/                   # 石英晶體振盪器函式庫（Xtal.dll, XTC3.dll）
PLCLib/                    # PLC 控制函式庫（MicrexSX.dll, MicrexF.dll, PLC.dll）
IonSrcLib/                 # 離子源函式庫（IonSrc.dll, MarkII.dll, KRI.dll）
Bin/                       # Release 輸出目錄，包含所有 DLL
```

### 關鍵原始碼檔案（位於 `AutoCoater/Auto/`）

| 檔案 | 用途 |
|------|------|
| `Device.cs` | 靜態類別，持有共用硬體實例（PLC、Xtal、IonSrc），透過 lock 實現執行緒安全初始化 |
| `Resource.cs` | 靜態設定路徑（`CONFIG_DIR` 等） |
| `MainWindow.xaml/.cs` | 中央樞紐（約 2200 行）— 選單系統、視窗管理、整體應用程式控制 |
| `XtalTest.xaml/.cs` | 基於計時器的石英晶體監控參考實作 |
| `PLCTest.xaml/.cs` | PLC 測試 / 控制介面 |
| `ProcessEditor.xaml/.cs` | 鍍膜製程定義編輯器 |
| `EGunEditor.xaml/.cs` | 電子槍設定編輯器 |
| `ConfigEditor.xaml/.cs` | 系統設定編輯器 |
| `FileConvertManager.cs` | TFC 轉 TXT 製程檔轉換（完整流程請參考 `製程檔轉換流程圖.md`） |

### 硬體裝置 API

```csharp
// PLC (MicrexSX)
Device.PLC.CrystalSwitch()    // 切換至下一個晶體位置（遞增 +1）
Device.PLC.iCrystalNo         // 目前晶體編號（int, 1-6）

// 石英晶體振盪器 (XTC3S)
Device.Xtal.dCurrentFrequency // 目前頻率讀數（double）
Device.Xtal.dCurrentThickness
Device.Xtal.dCurrentRate
Device.Xtal.dCurrentLife
Device.Xtal.QueryFinalThickness()
Device.Xtal.QueryToolFactor()
Device.Xtal.QueryDensity()
Device.Xtal.QueryZRatio()

// 離子源 (MarkII)
Device.IonSrc.<方法>
```

### 核心模式

**視窗管理** — 透過靜態字典實現單例模式。所有視窗遵循此模式：
```csharp
// 在 MainWindow.xaml.cs 中
if (WindowMap.ContainsKey("window_key")) { WindowMap["window_key"].Focus(); return; }
var window = new MyWindow();
WindowMap.Add("window_key", window);
window.ShowDialog();
```

**計時器系統** — 使用 `TimerManager` 的雙計時器架構：
- `TimerManager.AddUITimer(tag, interval, callback)` — UI 執行緒更新
- `TimerManager.AddTimer(tag, interval, callback)` — 背景資料輪詢
- 標準輪詢間隔：**250ms**
- 計時器生命週期：`GetTimerState()`、`StartTimer()`、`StopTimer()`

**多語系** — 透過 XAML 資源字典支援三種語言：
- `resources/values/default/StringResources.xaml`（繁體中文 — 主要語言）
- `resources/values/en_US/StringResources.xaml`
- `resources/values/zh_TW/StringResources.xaml`
- 所有視窗實作 `Language` 介面及 `SetLanguage()` 方法
- 存取模式：`this.FindResource("key").ToString()`

**裝置存取** — 透過 `Device` 靜態類別及 lock 物件確保執行緒安全。視窗可直接使用 `Device.PLC` / `Device.Xtal`，或建立自己的實例。

### 製程檔轉換

系統將舊版 `.tfc` 檔案（19 欄位格式）轉換為 `.txt` 檔案（14 欄位格式）。方法代碼映射：`1,4→XTL`、`2→TIME`、`3→CLEAN`、`9→SOAK`、`21,24→S1BOAT`、`34→S2BOAT`。完整流程圖請參考 [製程檔轉換流程圖.md](製程檔轉換流程圖.md)。

### 設定檔（執行階段位於 `D:\LP\config\`）

| 檔案 | 內容 |
|------|------|
| `Config.txt` | 系統全域設定（預設 PumpTime 等） |
| `XtalConfig.txt` | 石英晶體參數 |
| `PLCConfig.txt` / `PLCAddress.txt` | PLC 連線與位址對照 |
| `IonSrcConfig.txt` | 離子源參數 |
| `EGun.txt` | 電子槍組別定義（材料對 EGun 映射） |
| `Material.txt` | 材料名稱清單 |
| `Process.txt` / `ProcessConfig.txt` | 目前使用的製程定義 |

### 外部相依套件（NuGet）

- **LiveCharts 0.9.7** — 即時圖表
- **Newtonsoft.Json 13.0.4** — JSON 序列化
- **Gigasoft.ProEssentialsWpf 8.0** — 進階圖表（COM 元件）

## 開發慣例

- **語言**：C# 搭配 WPF/XAML，.NET Framework 4.8
- **UI 排版**：監控類視窗多使用 Canvas 定位（非 Grid）
- **命名規則**：公開成員 PascalCase，私有欄位 camelCase 加型別前綴（`iCount`、`dFrequency`、`lTimerID`、`bIsRunning`）
- **執行緒安全**：所有裝置存取必須受保護，請遵循 `Device.cs` 中既有的 lock 模式
- **平台限制**：必須維持 x86 — 硬體驅動 DLL 僅支援 32 位元
- **UI 語言**：預設為繁體中文 (zh_TW)，並提供英文 (en_US) 翻譯

<!-- source: Docs/ko/reference/installation.md @ 75723aeddc9e6c7ac600e9646bef102fda3b1b97 -->

# 安裝

本文件說明從 [Releases 頁面](https://github.com/bluekms/StaticDataPipeline/releases)下載的檔案與安裝方法。第一次使用的話，請先照著[開始使用的步驟 1](../01-getting-started.md#1-安裝)做一遍。

## 各階段所需項目

[Sdp 的運作流程](../02-introduction.md#sdp-的運作流程)的每個階段需要安裝的東西不同，只要準備自己所屬階段的那一列即可。

|階段|所需項目|
|-|-|
|**資料人員**|<ul><li>Excel</li><li>要在提交資料之前自行驗證時，需要 `ExcelColumnExtractor` 可執行檔</li><li>要產生標準表頭時，需要 `StaticDataHeaderGenerator` 可執行檔</li></ul>|
|**程式人員**|<ul><li>.NET 10 SDK</li><li>`Sdp.dll` 參考</li><li>`Sdp.SourceGenerator.dll` 分析器參考</li><li>要產生標準表頭時，需要 `StaticDataHeaderGenerator` 可執行檔</li></ul>|
|**建置管線**|<ul><li>`ExcelColumnExtractor` 可執行檔</li><li>用來建置專案的 .NET SDK</li></ul>|
|**執行階段**|<ul><li>`Sdp.dll`</li><li>建置出的專案組件</li><li>擷取出的 CSV 資料夾</li></ul>|

## 從 Releases 下載的檔案

|檔案|用途|
|-|-|
|`Sdp-v<版本>.zip`|程式庫。內含以下三個資料夾，只挑需要的資料夾使用|
|`Sdp.Tools-v<版本>-win-x64.zip`|Windows 用的工具。內含 `ExcelColumnExtractor.exe` 與 `StaticDataHeaderGenerator.exe`|
|`Sdp.Tools-v<版本>-linux-x64.zip`|Linux 用的工具。內含 `ExcelColumnExtractor` 與 `StaticDataHeaderGenerator`|

`Sdp-v<版本>.zip` 的資料夾如下。

|資料夾|用途|
|-|-|
|`net10.0`|供伺服器與工具專案參考。內含 `Sdp.dll`，以及放有語言資源的 `ko`、`ja`、`zh-Hans`、`zh-Hant` 資料夾|
|`netstandard2.1`|供 Unity 參考。只含 `Sdp.dll`|
|`analyzers`|內含原始碼產生器 `Sdp.SourceGenerator.dll`。伺服器與 Unity 使用同一個檔案|

目前尚未散發 NuGet 套件。

## 安裝工具

解壓縮工具 zip 會得到兩個可執行檔，兩個工具各自只有一個可執行檔。不必安裝 .NET 執行階段就能執行，也沒有需要放在一起的檔案。放在想要的資料夾，或加入 PATH 即可。

工具第一次執行時，會把可執行檔內含的執行階段解壓縮到暫存資料夾，之後都使用這一份。暫存資料夾在 Windows 是 `%TEMP%\.net`，在 Linux 是 `$HOME/.net`。如果環境無法寫入該資料夾，請以 `DOTNET_BUNDLE_EXTRACT_BASE_DIR` 環境變數指定其他資料夾。

在 Linux 上，系統必須有 ICU 程式庫（libicu）。大多數發行版都已內含，但 Docker 的精簡映像可能沒有。沒有的話，工具會顯示 `Couldn't find a valid ICU package installed on the system.` 訊息並停止。這時請以發行版的套件管理員安裝。

```bash
apt-get install -y libicu74
```

套件名稱中的數字因發行版的版本而異。Ubuntu 24.04 是 `libicu74`，Debian 12 是 `libicu72`。

### 工具所顯示訊息的語言

兩個工具會依 OS 的顯示語言顯示訊息。語言資源已包含在可執行檔中，不必另外下載。

|OS 的顯示語言|訊息|
|-|-|
|繁體中文|繁體中文|
|簡體中文|簡體中文|
|英文|英文|
|日文|日文|
|韓文|韓文|
|其他語言|英文|

以韓文為準。中文、英文、日文訊息由 AI 翻譯，可能有不自然的地方，敬請見諒。

`--help` 顯示的選項說明也依顯示語言而定。只有 `--help` 的前兩行（工具名稱與版本、Copyright）以及預設值標示 `(Default: ...)` 不論語言一律是英文。

在 Linux 上依 `LANG` 環境變數而定。`LANG=zh_CN.UTF-8` 是中文，`LANG=en_US.UTF-8` 是英文，`LANG=ja_JP.UTF-8` 是日文，`LANG=ko_KR.UTF-8` 是韓文。如果設定了 `LC_ALL` 或 `LC_MESSAGES`，會優先採用該值，其次才是 `LANG`。

在 Windows 上要不論 OS 語言一律固定為英文時，請設定 `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` 環境變數，用於將 CI 日誌固定為英文。這個變數不只固定訊息，而是固定工具處理序的整個文化特性。

## 參考 Sdp

如果已把 `Sdp-v<版本>.zip` 解壓縮到專案的 `libs` 資料夾，請在專案檔中新增以下內容。

```xml
<ItemGroup>
  <Reference Include="Sdp">
    <HintPath>libs\net10.0\Sdp.dll</HintPath>
  </Reference>
  <Analyzer Include="libs\analyzers\Sdp.SourceGenerator.dll" />
  <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="9.0.7" />
</ItemGroup>
```

- `Sdp.SourceGenerator.dll` 會在建置專案時產生 CSV 對應、資料表載入、外鍵驗證與檢視建置的程式碼。宣告記錄、資料表與 `StaticDataManager` 的專案，必須**以分析器的形式**參考這個 dll。
- 以 `<Reference HintPath>` 參考時，不會一併參考 `Sdp.dll` 相依的套件，因此要直接新增 `Microsoft.Extensions.Logging.Abstractions`（9.0.7）。`netstandard2.1` 資料夾的 `Sdp.dll` 配合 Unity，以 `Microsoft.Extensions.Logging.Abstractions` 8.0.0 與 `System.Collections.Immutable` 8.0.0 建置。使用這個 dll 時，也要新增 `System.Collections.Immutable`（8.0.0 以上）。

### Sdp 所顯示錯誤訊息的語言

Sdp 載入時顯示的錯誤訊息，也有繁體中文、簡體中文、英文、日文與韓文。把 `net10.0` 資料夾照解壓縮後的樣子保留，讓 `ko`、`ja`、`zh-Hans`、`zh-Hant` 資料夾位於 `Sdp.dll` 旁邊再參考，就會顯示符合 OS 顯示語言的訊息。只參考 `Sdp.dll` 時一律是英文。

在 Unity 中訊息以英文顯示。Unity 有時不會把語言資料夾的資源 dll 納入建置，因此 `netstandard2.1` 資料夾中完全沒有放入 `ko`、`ja`、`zh-Hans`、`zh-Hant` 資料夾。

加入 Unity 的方法，以及在 Unity 2021 LTS 這類無法執行 Sdp 原始碼產生器的環境中使用的方法，在[在 Unity 中使用](../guide-code/06-unity.md)中說明。產生的程式碼種類與確認方法在[原始碼產生器](./source-generator.md)中說明。

---

[目錄](../README.md)

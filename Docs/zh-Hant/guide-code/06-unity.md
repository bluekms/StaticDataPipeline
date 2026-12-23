<!-- source: Docs/ko/guide-code/06-unity.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 在 Unity 中使用

本文件說明如何把 Sdp 加入 Unity 專案並載入 CSV。記錄、資料表與 `GameStaticData` 的宣告方法和伺服器相同，建議先完成[開始使用](../01-getting-started.md)再閱讀。

Sdp 以建置專案時原始碼產生器所產生的程式碼讀取 CSV。執行時不使用反映來調查型別，因此在 IL2CPP 建置與程式碼剝離下也能照常運作。不需要 `link.xml`。

已確認在下列 Unity 版本可以載入與查詢。

|Unity|已確認的設定|
|-|-|
|Unity 2021.3|IL2CPP、Managed Stripping Level High 建置|
|Unity 6.3|編輯器與 Mono 建置|

## 操作順序

步驟 1 與步驟 2 依 Unity 版本分成不同的文件。請依使用的版本照著對應的文件操作，再回到本文件的步驟 3。

![依 Unity 版本區分的操作順序。Unity 6.0 以上依序是加入 Sdp.dll 與相依 DLL、將原始碼產生器加入為分析器，Unity 6.0 之前的版本依序是加入 Sdp.dll 與相依 DLL、在 Unity 外部產生程式碼。之後的配合 C# 9 宣告與 CSV 載入則相同。](./images/unity-setup-flow.svg)

|Unity|說明步驟 1 與步驟 2 的文件|
|-|-|
|Unity 6.0 以上|[在 Unity 6.0 以上的版本加入 Sdp](./06a-unity-setup-6.md)|
|Unity 6.0 之前|[在 Unity 6.0 之前的版本加入 Sdp](./06b-unity-setup-before-6.md)|

Sdp 的原始碼產生器在 Roslyn 4.3 以上的編譯器上執行。在 Unity 中，Unity 6.0（版本號碼 6000.0）是第一個使用 Roslyn 4.3 的版本，因此步驟 2 依版本而不同。可以在 Unity 手冊的 [Create and use a source generator](https://docs.unity3d.com/Manual/create-source-generator.html) 選擇版本來確認。

## 3. 配合 C# 9 宣告

Unity 2021.3 與 Unity 6.3 的編譯器最高支援 C# 9，執行階段是 .NET Standard 2.1。無論以哪一種方法加入原始碼產生器，在這之後推出的語法與型別都要改寫如下。

|不能使用的項目|在 Unity 中|
|-|-|
|類別的主要建構函式 `class GameStaticData(ILogger logger)`|不寫建構函式。要傳入日誌記錄器時，像[查看日誌](#查看日誌)那樣寫一般建構函式|
|沒有主體的類別 `class ItemTable : StaticDataTable<ItemRecord>;`|寫上空大括號的類別|
|檔案範圍的命名空間 `namespace MyGame;`|使用大括號的命名空間|
|在參數的 Attribute 中指向同一個記錄的參數的 `nameof(Kind)`|字串 `"Kind"`。這是在 Unity 2021.3 確認到的限制|
|`DateOnly`、`TimeOnly`|`DateTime`。前面兩個型別不在 .NET Standard 2.1 中|

```csharp
public partial class ItemTable : StaticDataTable<ItemRecord>
{
}

public partial class GameStaticData : StaticDataManager<GameStaticData.TableSet>
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

編譯記錄需要 `IsExternalInit` 型別，但 Unity 2021.3 與 Unity 6.3 沒有這個型別。請在 Unity 專案中放一個下列檔案。

```csharp
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit
    {
    }
}
```

## 4. CSV 載入

擷取出的 CSV 放在 `Assets/StreamingAssets` 下。依平台以兩種方法讀取。

|方法|可以使用的地方|
|-|-|
|`LoadAsync(資料夾路徑)`|CSV 以檔案形式存在的平台。Sdp 以 `File` 讀取|
|`LoadAsync(讀取委派)`|所有平台。Android 的 StreamingAssets 位於 APK 內，無法以 `File` 讀取，因此使用這個方法。從伺服器下載的 CSV 也以這個方法讀取|

### 以資料夾路徑載入

```csharp
var staticData = new GameStaticData();
await staticData.LoadAsync(Path.Combine(Application.streamingAssetsPath, "Csv"));
```

### 以讀取委派載入

讀取委派是接收 CSV 檔案名稱並傳回其內容的函式。檔案名稱是 `GameItems.Items.csv` 這類 `{檔案}.{工作表}.csv` 的形式。

```csharp
var staticData = new GameStaticData();
await staticData.LoadAsync(fileName => DownloadTextAsync(csvRootUrl + "/" + Uri.EscapeDataString(fileName)));
```

`csvRootUrl` 是 CSV 所在的位址，`DownloadTextAsync` 是專案中把位址的內容以字串傳回的函式，以 `UnityWebRequest` 撰寫。

- Sdp 對每個 CSV 檔案呼叫一次讀取委派。即使有多個資料表讀取同一個 CSV，也只呼叫一次。
- 讀取委派都在呼叫 `LoadAsync` 的執行緒上被呼叫。如果是在 `Start` 中呼叫，就是主執行緒，因此可以使用 `UnityWebRequest`。
- 讀取委派擲回的例外狀況會原樣放進 `LoadAsync` 擲回的 `AggregateException`。Sdp 不會附上檔案名稱，因此請在讀取委派中把位址放進例外狀況再擲回。
- `GameStaticData` 只建立一次，保存在 static 欄位或 DI 容器中持續使用。

## 主執行緒與載入

Sdp 等待讀取委派傳回的 `Task` 之後，接著剖析並驗證 CSV。傳入以 `UnityWebRequest` 讀取的讀取委派並在 `Start` 中載入時，各項工作在哪個執行緒上執行，已在 Unity 2021.3 的編輯器與 IL2CPP 建置中確認。

|執行的工作|執行的執行緒|
|-|-|
|呼叫讀取委派|主執行緒|
|CSV 剖析與驗證|執行緒集區的多個執行緒。資料表之間平行載入|
|`await staticData.LoadAsync(...)` 之後的程式碼|主執行緒|

載入期間主執行緒不會停止。載入結束後，可以直接寫操作 Unity 物件的程式碼。

首次載入結束之前，`Current` 是 `null`。請在 `await` `LoadAsync` 之後再查詢。

## 查看日誌

Sdp 把載入所花的時間寫入 `Microsoft.Extensions.Logging.ILogger`。要查看每個資料表所花的時間，請傳入日誌記錄器。

先在 `GameStaticData` 中寫接收 `ILogger` 的建構函式。

```csharp
public partial class GameStaticData : StaticDataManager<GameStaticData.TableSet>
{
    public GameStaticData(ILogger logger)
        : base(logger)
    {
    }

    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

在有 `using UnityEngine;` 的檔案中，`ILogger` 會與 `UnityEngine.ILogger` 衝突而發生編譯錯誤。在這種檔案中請寫成完整的 `Microsoft.Extensions.Logging.ILogger`。

Unity 沒有實作 `Microsoft.Extensions.Logging.ILogger` 的類別。請傳入專案所用日誌程式庫的日誌記錄器，或自行實作。實作方法在 Microsoft 文件的[建立自訂日誌記錄器](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/logging/custom-provider#create-the-custom-logger)中說明。

各層級寫入的內容在[載入與查詢](./03-load.md#日誌)中說明。

## 接下來閱讀

- `LoadAsync` 與 `Current`，以及重新載入的方法在[載入與查詢](./03-load.md)中說明。
- 自動執行擷取與載入檢查的方法在[建置管線的設定方法](./05-build-pipeline.md)中說明。
- 產生的程式碼種類與確認方法在[原始碼產生器](../reference/source-generator.md)中說明。
- 從 Releases 下載的檔案在[安裝](../reference/installation.md)中說明。

---

[目錄](../README.md)

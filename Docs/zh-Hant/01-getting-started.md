<!-- source: Docs/ko/01-getting-started.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 開始使用

照著本文件做完，就能在 C# 執行階段載入並查詢三個 Excel 工作表的資料。安裝在步驟 1 說明，不必先讀其他文件。

全部做完後，會完成以下內容。

- 含有三個工作表的 Excel 檔案 `GameItems.xlsx`
- 為每個工作表各自宣告的記錄與資料表
- 呼叫一次 `LoadAsync` 就同時載入三個資料表的 `GameStaticData`
- 在載入的資料表中以鍵尋找列並輸出的程式

這裡只說明 Sdp 的核心。外鍵與檢視等功能在[接下來閱讀](#接下來閱讀)列出的文件中說明。

## 人要做的事

使用 Sdp 時，需要人親手製作的只有 Excel 檔案與 C# 宣告兩樣。**資料人員**填寫 Excel，**程式人員**以 C# 宣告記錄。只要約定好 Excel 檔案名稱、工作表名稱與欄名，資料人員與程式人員就不必互相等待，可以各自作業。

![使用 Sdp 的順序。程式人員在步驟 1 ~ 3 安裝並宣告，在步驟 4 建置專案。資料人員在步驟 5 編寫工作表。建置管線的步驟 6 擷取 CSV 會接收記錄與 Excel 並產生 CSV，執行階段的步驟 7 載入與查詢則接收 CSV 與組件。](./images/getting-started-flow.svg)

黃色是由人親手製作的步驟，藍色是由 Sdp 處理的步驟。

步驟 2 ~ 4 與步驟 5 可以同時進行。資料人員與程式人員各自完成的內容會在步驟 6 合在一起，因為擷取工具會同時讀取記錄與 Excel。

## 1. 安裝

需要 .NET 10 SDK。

請從 [Releases 頁面](https://github.com/bluekms/StaticDataPipeline/releases)下載兩個檔案。

- `Sdp-v<版本>.zip`
- `Sdp.Tools-v<版本>-win-x64.zip`（Linux 則為 `Sdp.Tools-v<版本>-linux-x64.zip`）

建立一個主控台專案。

```bash
dotnet new console -o MyGame
```

`Sdp-v<版本>.zip` 解壓縮到 `MyGame/libs` 資料夾。工具 zip 裡的擷取工具 `ExcelColumnExtractor.exe` 放在 `MyGame` 資料夾。擷取工具會在步驟 6 用到。

在 `MyGame/MyGame.csproj` 新增以下內容。

```xml
<ItemGroup>
  <Reference Include="Sdp">
    <HintPath>libs\net10.0\Sdp.dll</HintPath>
  </Reference>
  <Analyzer Include="libs\analyzers\Sdp.SourceGenerator.dll" />
  <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="9.0.7" />
</ItemGroup>
```

- `Sdp.dll` 是定義了 Attribute 與 `StaticDataTable`、`StaticDataManager` 的程式庫。
- `Sdp.SourceGenerator.dll` 會在建置專案時產生讀取 CSV 的程式碼。這不是執行時使用的程式庫，因此以 `<Analyzer>` 指定，**以分析器的形式**參考。
- `Microsoft.Extensions.Logging.Abstractions` 是 `Sdp.dll` 使用的套件。直接參考 dll 時不會一併參考這個套件，因此要另外新增。

本文件要建立的資料夾如下。

```
MyGame/
├── MyGame.csproj
├── ExcelColumnExtractor.exe
├── libs/               Sdp-v<版本>.zip 解壓縮後的資料夾
│   ├── net10.0/
│   │   └── Sdp.dll
│   └── analyzers/
│       └── Sdp.SourceGenerator.dll
├── Program.cs          步驟 7
├── GameStaticData.cs   步驟 3
├── Records/            步驟 2
│   └── GameRecords.cs
├── Excels/             步驟 5
│   └── GameItems.xlsx
└── csv/                在步驟 6 產生
```

Releases 的其他檔案，以及工具所顯示訊息的語言，在[安裝](./reference/installation.md)中說明。如果是 Unity 專案，請在完成本文件後接著閱讀[在 Unity 中使用](./guide-code/06-unity.md)。

## 2. 宣告記錄

建立 `Records/GameRecords.cs`。

```csharp
using Sdp.Attributes;

public enum ItemCategory
{
    Consumable,
    Weapon,
    Armor,
}

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    [Range(0, 1_000_000)] int Price,
    ItemCategory Category);

[StaticDataRecord("GameItems", "Heroes")]
public sealed partial record HeroRecord(
    int Id,
    string Name,
    int Level);

[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    [RegularExpression(@"^.{1,50}$")] string Title,
    int RewardItemId);
```

- **`[StaticDataRecord("檔案", "工作表")]`** 的第一個引數是不含副檔名的 Excel 檔案名稱，第二個引數是工作表名稱。`ItemRecord` 會讀取 `GameItems.xlsx` 的 `Items` 工作表，擷取出的 CSV 為 `GameItems.Items.csv`。
- **參數名稱就是工作表的表頭名稱**。
- **`partial`** 一定要加，因為原始碼產生器會在自行宣告的型別上附加程式碼。記錄、資料表、TableSet，以及繼承 `StaticDataManager` 的型別，全都要宣告為 `partial`。
- **`sealed`** 一定要加在記錄上。`sealed` 的記錄在比較值時不經過虛擬呼叫，對效能有利。漏掉的話，專案建置會因錯誤而停止。資料表與繼承 `StaticDataManager` 的型別可以不加。
- **`[Key]`** 會檢查 `Id` 值在每一列是否都不同。套用了 `[Key]` 的參數會成為尋找這個記錄的鍵，原始碼產生器會在資料表中產生以鍵尋找的 `Get`、`TryGet`。
- **`[Range(0, 1_000_000)]`** 會檢查 `Price` 值是否在 0 到 1,000,000 之間。
- **`[RegularExpression(@"^.{1,50}$")]`** 會檢查 `Title` 值是否符合規則運算式。這裡是 1 ~ 50 個字元。

這三個 Attribute 的檢查，在步驟 6 擷取 CSV 時與步驟 7 載入時都會執行。因此資料人員可以在提交資料之前，先在自己的 PC 上執行擷取工具確認值。

## 3. 宣告資料表與 StaticDataManager

建立 `GameStaticData.cs`。資料表繼承 `StaticDataTable<記錄>`，`GameStaticData` 繼承 `StaticDataManager<TableSet>`。

```csharp
using Microsoft.Extensions.Logging;
using Sdp.Manager;
using Sdp.Table;

public partial class ItemTable : StaticDataTable<ItemRecord>;

public partial class HeroTable : StaticDataTable<HeroRecord>;

public partial class QuestTable : StaticDataTable<QuestRecord>;

public partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

- 資料表的主體留空。只要這樣宣告，就能從資料表的 `Records` 讀取工作表的所有記錄。`Records` 會保持 CSV 中輸入的列順序。
- `ItemRecord` 有 `[Key]`，因此原始碼產生器會在 `ItemTable` 產生 `Get(int key)` 與 `TryGet`。沒有 `[Key]` 的 `HeroTable`、`QuestTable` 則不會產生。需要以非鍵的欄尋找時，請在資料表中自行定義索引。方法在[新增記錄與資料表](./guide-code/01-record-and-table.md)中說明。
- `GameStaticData` 要載入的資料表，寫成 **TableSet** 記錄的參數。新增工作表時，在 TableSet 的參數清單中新增一行。
- 記錄、資料表、TableSet 與 `GameStaticData` 必須在同一個專案中。

## 4. 建置專案

完成到這裡後，請建置專案。

```bash
dotnet build
```

沒有 Excel 或 CSV 也可以進行。

建置如果因 `SDP` 開頭的錯誤而停止，表示宣告有缺陷，最常見的是漏掉 `partial`。各項錯誤的意義與修正方法在[診斷代碼](./reference/diagnostics.md)中說明。

## 5. 編寫工作表

建立 `Excels/GameItems.xlsx`，並放入 `Items`、`Heroes`、`Quests` 三個工作表。每個工作表從 `A1` 開始寫一列表頭，並在下方填入資料。表頭直接使用步驟 2 寫的參數名稱。

`Items` 工作表：

|       | **A** | **B**  | **C** | **D**      |
|-------|-------|--------|-------|------------|
| **1** | Id    | Name   | Price | Category   |
| **2** | 1     | Potion | 100   | Consumable |
| **3** | 2     | Sword  | 5000  | Weapon     |
| **4** | 3     | Shield | 4000  | Armor      |

`Heroes` 工作表：

|       | **A** | **B**  | **C** |
|-------|-------|--------|-------|
| **1** | Id    | Name   | Level |
| **2** | 1     | Knight | 10    |
| **3** | 2     | Archer | 8     |

`Quests` 工作表：

|       | **A** | **B**         | **C**        |
|-------|-------|---------------|--------------|
| **1** | Id    | Title         | RewardItemId |
| **2** | 1     | First Steps   | 1            |
| **3** | 2     | Forge a Sword | 2            |

- `Category` 填寫 enum 的成員名稱，區分大小寫。
- 工作表中可以另外放備註這類記錄中沒有的欄。擷取工具只會擷取記錄需要的欄。
- 這個範例的表頭很短，記錄的結構描述也單純，所以用手寫即可。結構描述複雜的記錄，表頭請以[標準表頭產生工具](./guide-common/standard-header.md)產生後貼到工作表。

## 6. 擷取 CSV

在 `MyGame` 資料夾執行步驟 1 下載的擷取工具。

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv
```

|引數|意義|
|-|-|
|`--record-path`|記錄 `.cs` 檔案所在的資料夾|
|`--excel-path`|Excel 檔案所在的資料夾|
|`--output-path`|寫入 CSV 的資料夾|

在 Linux 上只需把可執行檔的名稱改為 `ExcelColumnExtractor`。

擷取工具會在 `csv` 資料夾為每個工作表各產生一個 CSV。檔案名稱的形式為 `{檔案}.{工作表}.csv`。

```
csv/
├── GameItems.Items.csv
├── GameItems.Heroes.csv
└── GameItems.Quests.csv
```

`GameItems.Items.csv`：

```
Id,Name,Price,Category
1,Potion,100,Consumable
2,Sword,5000,Weapon
3,Shield,4000,Armor
```

擷取工具在產生 CSV 的同時，也會檢查工作表中是否有記錄要求的表頭、儲存格的值是否符合型別、是否遵守 `[Range]` 與 `[RegularExpression]`，以及 enum 名稱是否正確。只要有一項不符，就會在日誌中記下是哪個工作表的哪一欄，然後傳回非 0 的結束代碼。

請把 `Items` 工作表的其中一個 `Price` 改成 `2000000` 再執行一次。這個值超出 `[Range(0, 1_000_000)]`，因此擷取失敗。確認後請把值改回來。

## 7. 載入與查詢

把 `Program.cs` 改成以下內容。

```csharp
using Microsoft.Extensions.Logging.Abstractions;

var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
await staticData.LoadAsync("./csv");

var tables = staticData.Current;

var sword = tables.ItemTable.Get(2);
Console.WriteLine($"{sword.Name}: {sword.Price}");

foreach (var quest in tables.QuestTable.Records)
{
    Console.WriteLine($"{quest.Id} {quest.Title}");
}
```

```bash
dotnet run
```

```
Sword: 5000
1 First Steps
2 Forge a Sword
```

- 把 CSV 資料夾的路徑傳給 `LoadAsync`，就會載入並驗證 TableSet 的所有資料表。
- 再次呼叫 `LoadAsync` 會載入新資料。在載入與驗證完成之前，仍可繼續查詢原有的資料表，完成後會以原子方式將 `Current` 替換為新資料。
- 呼叫資料表時，一定要經由 `Current` 這一處。如果把資料表另外保存起來使用，再次呼叫 `LoadAsync` 之後，舊資料與新資料可能會混在一起。詳細內容在[載入與查詢](./guide-code/03-load.md)中說明。
- 執行時需要的只有建置出的組件與 `csv` 資料夾，不需要 Excel 與擷取工具。

新增工作表時，請新增一個記錄、一個資料表與一個 TableSet 參數，然後重複步驟 2 到步驟 7。

## 接下來閱讀

|內容|文件|
|-|-|
|編寫工作表的方法|[編寫工作表](./guide-data/01-sheet.md)|
|提交資料之前的確認方法|[擷取並確認資料](./guide-data/02-extract.md)|
|為結構描述複雜的記錄編寫表頭的方法|[產生與使用標準表頭](./guide-common/standard-header.md)|
|以非鍵的欄查詢的方法|[新增記錄與資料表](./guide-code/01-record-and-table.md)|
|參考其他工作表的值的欄如何驗證|[資料表之間的參考驗證](./guide-code/02-foreign-keys.md)|
|在伺服器上重新載入資料的方法|[載入與查詢](./guide-code/03-load.md)|
|在 CI 中執行擷取的方法|[建置管線的設定方法](./guide-code/05-build-pipeline.md)|
|在 Unity 中使用的方法|[在 Unity 中使用](./guide-code/06-unity.md)|
|Sdp 的優點與運作流程|[簡介](./02-introduction.md)|

---

[目錄](./README.md)

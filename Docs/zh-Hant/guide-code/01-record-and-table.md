<!-- source: Docs/ko/guide-code/01-record-and-table.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 新增記錄與資料表

要在程式中使用一個工作表，需要宣告一個記錄與一個資料表。本文件沿用[開始使用](../01-getting-started.md)的 `GameItems` 範例，說明宣告的方法，以及在資料表中尋找列的方法。

|宣告|作用|
|-|-|
|記錄|決定工作表的一列由哪些欄組成，也一併寫明欄的值必須符合的條件|
|資料表|存放所有載入的記錄，並提供尋找列的方法。可以自行新增索引與驗證|
|TableSet|`StaticDataManager` 要載入的資料表清單|

## 宣告記錄

記錄以套用了 `[StaticDataRecord]` 的 `sealed partial record` 宣告。一個參數對應工作表的一欄。

```csharp
using Sdp.Attributes;

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    int Price);
```

- 第一個引數是不含副檔名的 Excel 檔案名稱，第二個引數是工作表名稱。擷取出的 CSV 名稱會是 `GameItems.Items.csv`。
- 參數名稱就是工作表的表頭名稱，連大小寫都必須相同。
- 工作表可以有記錄中沒有的其他欄。擷取工具只擷取記錄中有的欄。
- `partial` 一定要加。原始碼產生器會把讀取 CSV 的程式碼附加到這個記錄上。
- `sealed` 也一定要加。沒有 `sealed` 的 record 每次比較兩個值都會產生虛擬呼叫。

### 各工作表的起始儲存格不同時

起始儲存格在執行擷取工具時以 `--start-cell` 指定。如果只有某個工作表從其他儲存格開始，請在該記錄的第三個引數寫上儲存格位址。

```csharp
[StaticDataRecord("GameItems", "Heroes", "B3")]
public sealed partial record HeroRecord(
    [Key] int Id,
    string Name,
    int Level);
```

寫了第三個引數的記錄，不論 `--start-cell` 為何，都從該儲存格讀取。

## 為欄加上條件

以參數的型別與 Attribute 決定欄的值必須符合的條件。擷取 CSV 時與載入資料時都會檢查這些條件。

```csharp
public enum ItemCategory
{
    Consumable,
    Weapon,
    Armor,
}

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    [ColumnName("ItemName")] string Name,
    [Range(0, 1_000_000)] int Price,
    ItemCategory Category,
    [NullString("-")] string? Description);
```

這個記錄讀取的 `Items` 工作表如下。這裡把[開始使用](../01-getting-started.md)工作表中的 `Name` 表頭改成 `ItemName`，並新增了 `Description` 與 `Memo` 欄。

|       | **A** | **B**    | **C** | **D**      | **E**       | **F**    |
|-------|-------|----------|-------|------------|-------------|----------|
| **1** | Id    | ItemName | Price | Category   | Description | Memo     |
| **2** | 1     | Potion   | 100   | Consumable | Heals 50 HP | 初期獎勵 |
| **3** | 2     | Sword    | 5000  | Weapon     | -           |          |
| **4** | 3     | Shield   | 4000  | Armor      | -           | 確認平衡 |

`Memo` 是記錄中沒有的欄，即使留在工作表中也不會被擷取。

|宣告|意義|
|-|-|
|`[ColumnName("ItemName")]`|工作表的表頭名稱與參數名稱不同時填寫。這一欄的表頭是 `ItemName`|
|`[Range(0, 1_000_000)]`|值必須在 0 到 1,000,000 之間|
|`ItemCategory Category`|型別為 enum 時，在儲存格填入成員名稱。區分大小寫|
|`[NullString("-")] string?`|可以沒有值的欄。儲存格填入 `-` 時讀取為 `null`|

- 可以沒有值的欄，要把型別宣告為 nullable，並且一定要同時套用 `[NullString]`。漏掉的話，專案建置會因錯誤而停止。
- 不是 nullable 的欄不能套用 `[NullString]`。
- 用什麼當作沒有值的標記，要與資料人員一起決定，並與[編寫工作表](../guide-data/01-sheet.md)中向資料人員說明的內容一致。

其他 Attribute 在[目錄的參考](../README.md#5-參考)中逐一說明。在一欄中存放多個值，或在記錄中放入記錄的方法，在[集合](../reference/types/collections.md)與[巢狀記錄](../reference/types/nested-records.md)中說明。結構描述複雜的記錄，表頭請依照[產生與使用標準表頭](../guide-common/standard-header.md)建立。

## 宣告資料表

資料表以繼承 `StaticDataTable<記錄>` 的 `partial class` 宣告。不新增功能的話，一行就夠了。

```csharp
using Sdp.Table;

public partial class ItemTable : StaticDataTable<ItemRecord>;

public partial class HeroTable : StaticDataTable<HeroRecord>;
```

宣告的資料表必須寫成 TableSet 的參數才會載入。

```csharp
public partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable);
}
```

- 以資料表的 `Records` 讀取工作表的所有記錄。`Records` 是 `ImmutableArray<ItemRecord>`，並保持 CSV 的列順序。
- 資料表直接繼承 `StaticDataTable<記錄>`。經由其他類別繼承時，專案建置會因錯誤而停止。
- 沒有宣告建構函式時，由原始碼產生器產生。自行宣告時，請宣告為接收一個 `ImmutableArray<記錄>` 的建構函式。
- 記錄、資料表、TableSet 要宣告在同一個專案中。

載入的方法在[載入與查詢](./03-load.md)中說明。

## 以鍵尋找

在記錄的一個參數套用 `[Key]`，原始碼產生器就會在資料表產生 `Get` 與 `TryGet`。資料表不需要另外寫任何東西。

```csharp
var tables = staticData.Current;

var sword = tables.ItemTable.Get(2);

if (tables.ItemTable.TryGet(99, out var item))
{
    Console.WriteLine(item.Name);
}
```

|方法|沒有該鍵時|
|-|-|
|`Get(key)`|擲回 `KeyNotFoundException`|
|`TryGet(key, out record)`|傳回 `false`|

`Get` 擲回的例外狀況訊息如下。

```
Key '99' not found in 'ItemRecord'.
```

- 每個記錄只能在一個參數套用 `[Key]`，而且不能套用在 nullable 參數上。
- 套用了 `[Key]` 的欄，每一列的值都必須不同。同一個值出現兩次時，擷取與載入都會失敗。
- 原始碼產生器不會為沒有 `[Key]` 的記錄的資料表產生 `Get` 與 `TryGet`。
- 如果資料表已自行宣告接收鍵型別的 `Get` 或 `TryGet`，就不會產生。

### 不建立鍵索引

有鍵但不需要以鍵尋找的資料表，請套用 `[NoKeyIndex]`。由於不產生 `Get` 與 `TryGet`，可以省下一個索引的記憶體與載入時間。

```csharp
[NoKeyIndex]
public partial class HeroTable : StaticDataTable<HeroRecord>;
```

即使套用 `[NoKeyIndex]`，仍會照常檢查鍵值是否重複。

## 以非鍵的欄尋找

要以非鍵的欄尋找，請在資料表中自行放置索引。索引有兩種。

|索引|使用情況|`Get` 的結果|
|-|-|-|
|`UniqueIndex<鍵, 記錄>`|每一列的值都不同的欄|一個記錄。沒有時為 `KeyNotFoundException`|
|`MultiIndex<鍵, 記錄>`|有多列具有相同值的欄|記錄清單。沒有時為空清單|

以下資料表以名稱尋找一個道具，並以分類尋找多個道具。

```csharp
using System.Collections.Immutable;
using Sdp.Table;

public partial class ItemTable : StaticDataTable<ItemRecord>
{
    private readonly UniqueIndex<string, ItemRecord> byName;
    private readonly MultiIndex<ItemCategory, ItemRecord> byCategory;

    public ItemTable(ImmutableArray<ItemRecord> records)
        : base(records)
    {
        byName = new UniqueIndex<string, ItemRecord>(records, x => x.Name);
        byCategory = new MultiIndex<ItemCategory, ItemRecord>(records, x => x.Category);
    }

    public ItemRecord GetByName(string name)
    {
        return byName.Get(name);
    }

    public IReadOnlyList<ItemRecord> GetByCategory(ItemCategory category)
    {
        return byCategory.Get(category);
    }
}
```

```csharp
var shield = tables.ItemTable.GetByName("Shield");
var weapons = tables.ItemTable.GetByCategory(ItemCategory.Weapon);
```

- 索引在建構函式中建立。建構函式接收一個 `ImmutableArray<ItemRecord>` 並傳給 `base`。
- 由 `[Key]` 產生的 `Get`、`TryGet`，在自行放置索引的資料表中也照樣可用。
- `UniqueIndex` 也有 `TryGet`。可能沒有值的查詢，請公開 `TryGet`。
- `UniqueIndex` 在建立時會檢查值是否重複。如果有兩個同名的道具，就會擲回 `InvalidOperationException`，載入失敗。`LoadAsync` 會把這個例外狀況放進 `AggregateException` 的 `InnerExceptions` 再擲回。

```
Duplicate key 'Sword' in 'ItemRecord'.
```

## 在資料表進行的額外驗證

單一欄的值以 `[Range]` 這類 Attribute 檢查。必須同時檢視多列的規則無法用 Attribute 表達，因此要覆寫資料表的 `Validate` 來檢查。違反規則時擲回例外狀況。

以下範例檢查每個分類是否至少有一個道具。

```csharp
public partial class ItemTable : StaticDataTable<ItemRecord>
{
    protected override void Validate()
    {
        foreach (var category in Enum.GetValues<ItemCategory>())
        {
            if (!Records.Any(x => x.Category == category))
            {
                throw new InvalidOperationException($"沒有分類為 '{category}' 的道具。");
            }
        }
    }
}
```

- `Validate` 在資料表建立之後立刻被呼叫。擲回例外狀況時載入失敗。擲回的例外狀況會放在 `LoadAsync` 所擲回的 `AggregateException` 的 `InnerExceptions` 中。
- `Validate` 只在載入時執行，擷取工具不做這項檢查。只需單一欄就能檢查的規則要以 Attribute 宣告，資料人員才能在擷取時事先確認。
- 指向其他資料表之值的欄，不用 `Validate`，而是以 `[ForeignKey]` 檢查。方法在[資料表之間的參考驗證](./02-foreign-keys.md)中說明。

## 接下來閱讀

- 指向其他工作表之值的欄，在[資料表之間的參考驗證](./02-foreign-keys.md)中說明。
- 載入與重新載入已宣告資料表的方法，在[載入與查詢](./03-load.md)中說明。
- 把多個資料表組合起來查詢的方法，在[定義檢視](./04-views.md)中說明。
- 資料表與索引的所有成員，在 [`StaticDataTable`](../reference/classes/StaticDataTable.md)、[`UniqueIndex`](../reference/classes/UniqueIndex.md)、[`MultiIndex`](../reference/classes/MultiIndex.md) 中說明。
- 擷取與載入時所做檢查的完整清單，在[驗證](../reference/validation.md)中說明。
- 建置專案時出現的 `SDP` 錯誤的意義與修正方法，在[診斷代碼](../reference/diagnostics.md)中說明。

---

[目錄](../README.md)

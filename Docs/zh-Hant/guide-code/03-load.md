# 載入與查詢

說明如何在程式中載入擷取出的 CSV 並查詢資料表，也一併說明重新載入資料的方法，以及載入失敗時會發生什麼事。

範例沿用[開始使用](../01-getting-started.md)的 `GameItems`。

## StaticDataManager 與 TableSet

載入由繼承 `StaticDataManager<TableSet>` 的型別負責。要載入的資料表寫成 **TableSet** 記錄的參數。

```csharp
using Microsoft.Extensions.Logging;
using Sdp.Manager;

public partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

宣告不符合以下規則時，建置專案時會出現錯誤。

- 繼承 `StaticDataManager` 的型別要宣告為 `partial`。
- TableSet 要宣告為 record 並加上 `partial`。
- TableSet 的資料表參數不加 `?`。寫在 TableSet 中的資料表一律全部載入。
- TableSet 與資料表要和繼承 `StaticDataManager` 的型別宣告在同一個專案中。

傳給建構函式的 `ILogger` 會留下載入所花的時間。留下的內容在[日誌](#日誌)中說明。

## LoadAsync

`LoadAsync` 有兩種。

|形式|使用場合|
|-|-|
|`LoadAsync(string csvDir)`|可以用檔案路徑讀取 CSV 資料夾的場合。伺服器與 PC 程式屬於這一類|
|`LoadAsync(Func<string, Task<string>> readCsvAsync)`|無法用檔案路徑讀取的場合。Unity Android 的 StreamingAssets 或下載的資料屬於這一類|

傳入資料夾路徑時，會從該資料夾為每個資料表讀取 `{檔案}.{工作表}.csv`。

```csharp
var staticData = new GameStaticData(logger);
await staticData.LoadAsync("./csv");
```

讀取委派接收 CSV 檔案名稱，並傳回該檔案的內容。Sdp 只傳入 `GameItems.Items.csv` 這樣的檔案名稱，至於從哪裡、如何讀取該檔案，由委派決定。

```csharp
await staticData.LoadAsync(fileName => File.ReadAllTextAsync(Path.Combine("./csv", fileName)));
```

- 每個檔案會呼叫委派一次。
- 呼叫全都發生在呼叫 `LoadAsync` 的執行緒上。讀取之後的剖析與檢查不會回到該執行緒執行。
- 在 Unity 中使用的範例在[在 Unity 中使用](./06-unity.md)中說明。

## 載入順序

`LoadAsync` 會在讀取並檢查完所有新資料之後，以原子方式替換 `Current`。

![載入順序。依序通過各資料表的 CSV 讀取與檢查、外鍵檢查、StaticDataManager.Validate 之後，就會替換 Current。三個步驟中只要有一個失敗，Current 就維持不變。](./images/load-flow.svg)

|順序|執行的工作|
|-|-|
|1|為 TableSet 的每個資料表讀取 CSV 並建立記錄。檢查型別、`[Range]`、`[RegularExpression]` 這類欄的條件與 `[Key]` 的重複，並呼叫資料表的 `Validate`|
|2|所有資料表載入後，檢查套用了 `[ForeignKey]` 的欄的值是否存在於所指向的資料表|
|3|如果在繼承 `StaticDataManager` 的型別中覆寫了 `Validate`，就加以呼叫|
|4|以原子方式把 `Current` 替換為新的 TableSet，並把所花的時間寫入日誌。讀取的一方會完整取得舊 TableSet 或新 TableSet 其中之一|

- 步驟 1 以非同步方式同時載入資料表。先開始所有資料表的讀取，再一起等待，因此讀取某個資料表的檔案時，其他資料表的載入不會停下來。
- 即使一個資料表失敗，其餘資料表仍會載入到底。因此失敗的資料表有多個時，也可以一次看到所有錯誤。
- 欄的條件在擷取 CSV 時與載入時都會檢查。即使 CSV 在擷取之後有所變動，錯誤的值也會在載入時被擋下。

宣告外鍵的方法在[資料表之間的參考驗證](./02-foreign-keys.md)中說明，資料表的 `Validate` 在[新增記錄與資料表](./01-record-and-table.md)中說明。

### 同時檢視多個資料表的驗證

必須同時檢視多個資料表的規則，寫在繼承 `StaticDataManager` 的型別的 `Validate` 中。由於接收的是已通過外鍵檢查的 TableSet，可以用套用了 `[ForeignKey]` 的欄的值去尋找其他資料表的記錄。以下範例的規則是價格為 0 的道具不能當作任務獎勵。此專案已在 `RewardItemId` 套用 `[ForeignKey("ItemTable", "Id")]`。

```csharp
public partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);

    protected override void Validate(TableSet tableSet)
    {
        foreach (var quest in tableSet.QuestTable.Records)
        {
            var reward = tableSet.ItemTable.Get(quest.RewardItemId);
            if (reward.Price == 0)
            {
                throw new InvalidOperationException($"任務 {quest.Id} 的獎勵道具 {reward.Id} 價格為 0，不能當作獎勵。");
            }
        }
    }
}
```

違反規則時在 `Validate` 中擲回例外狀況。擲回的例外狀況會原封不動傳到呼叫 `LoadAsync` 的地方，`Current` 不會被替換。

## 以 Current 查詢

載入的資料表從 `Current` 取出。**`Current` 只讀取一次並存入變數，再從該變數取出資料表**。

```csharp
var tables = staticData.Current;

foreach (var quest in tables.QuestTable.Records)
{
    var reward = tables.ItemTable.Get(quest.RewardItemId);
    Console.WriteLine($"{quest.Title}: {reward.Name}");
}
```

```
First Steps: Potion
Forge a Sword: Sword
```

`Current` 每次讀取都會傳回當下的 TableSet。如果兩次讀取之間資料重新載入了，就會拿到不同的 TableSet。

```csharp
// 如果兩行之間資料重新載入，questTable 是舊資料，itemTable 是新資料。
var questTable = staticData.Current.QuestTable;
var itemTable = staticData.Current.ItemTable;
```

![只讀取一次 Current 與每個資料表各讀取一次的比較。只讀取一次時，工作 A 從當時取得的 TableSet 取出 QuestTable 與 ItemTable，因此即使處理途中資料重新載入，兩個資料表都是舊資料。重新載入之後才開始的工作 B，兩個資料表都是新資料。每個資料表各讀取一次時，工作 A 在重新載入之前取得的 QuestTable 是舊資料，之後取得的 ItemTable 是新資料。](./images/current-read-once.svg)

- 不在 `GameStaticData` 另外建立 `ItemTable` 這類屬性，也是同樣的原因。讀取屬性兩次，就等於讀取 `Current` 兩次。
- 一旦取得，TableSet 與其中的資料表、記錄就不會改變，可以從多個執行緒同時讀取。
- 首次載入完成之前，`Current` 是 `null`。沒有另外提供告知載入是否完成的屬性，因此請在第一次 `LoadAsync` 完成之後再開始查詢。

在同時宣告了檢視的專案中，`Current` 會分成 `Current.Tables` 與 `Current.Views`，在[定義檢視](./04-views.md)中說明。

## 重新載入

要重新載入資料，請再呼叫一次 `LoadAsync`。

```csharp
await staticData.LoadAsync("./csv");
```

- 新資料的載入與檢查全部完成之後才替換 `Current`。在那之前 `Current` 傳回舊資料，因此不必中斷服務。
- **重新載入失敗時，`Current` 仍是原本的舊資料**。即使提交了錯誤的資料，程式仍會以最後一次成功的資料繼續運作。

如果在 `LoadAsync` 完成之前又呼叫同一個物件的 `LoadAsync`，後面的呼叫會以 `InvalidOperationException` 失敗。先開始的載入會照常進行。

```
LoadAsync 已在執行中。不支援並行載入。
```

## 失敗時

載入失敗時，`LoadAsync` 會擲回例外狀況。例外狀況依失敗的步驟而不同。

|失敗之處|例外狀況|例外狀況訊息的開頭|
|-|-|-|
|資料表載入|`AggregateException`|`一個或多個資料表載入失敗。`|
|外鍵檢查|`AggregateException`|`外鍵驗證失敗。`|
|覆寫的 `Validate`|在 `Validate` 中擲回的例外狀況|自行撰寫的訊息|

`AggregateException` 的 `Message` 是在上述訊息之後以括號附上內部例外狀況的訊息。錯誤逐一放在 `InnerExceptions` 中。資料表載入時每個失敗的資料表各一個，外鍵檢查時每個不存在於所指向資料表的值各一個。沒有 CSV 檔案的資料表，其錯誤是 `FileNotFoundException`。

```csharp
try
{
    await staticData.LoadAsync("./csv");
}
catch (AggregateException error)
{
    var messages = error.InnerExceptions
        .Select(inner => inner.Message)
        .ToList();
}
```

`messages` 是要顯示在畫面或編輯器視窗中的訊息。載入 `Items` 工作表中有一個 `Price` 為 `2000000` 的 CSV 時，清單中會有這一則訊息。

```
Excel 檔案 'GameItems' 的工作表 'Items'（記錄 ItemRecord，CSV 第 3 列）：欄 'Price' 的值 '2000000' 必須介於 '0' 與 '1000000' 之間。
```

- 錯誤指向的不是 CSV 檔案，而是需要修正的 Excel 檔案與工作表。列是 CSV 的列號，表頭是第 1 列。
- `LoadAsync` 對每個資料表只告知最先遇到的一個錯誤。擷取工具則會顯示一個工作表的所有錯誤。
- **Sdp 會把載入失敗的錯誤以一筆 `Error` 日誌寫入傳給建構函式的 `ILogger`**。其形式在下方的[日誌](#日誌)中說明。錯誤的內容已經在日誌中，因此不在 `catch` 中再次寫入日誌。
- 錯誤訊息依執行環境的顯示語言而定。本文件的範例為繁體中文。

錯誤訊息的完整清單在[驗證](../reference/validation.md)中說明。

## 日誌

載入時，傳給建構函式的 `ILogger` 會留下以下內容。

|層級|訊息|時機|
|-|-|-|
|`Information`|`LoadAsync 完成 (12ms)`|替換 `Current` 之後一次|
|`Error`|`LoadAsync 失敗 (12ms，錯誤 2 個)`|載入失敗、擲回例外狀況之前一次。從下一行起每行寫一個錯誤|
|`Warning`|`LoadAsync 取消 (12ms)`|錯誤全部是取消（`OperationCanceledException`）時一次，取代 `Error` 日誌。不寫錯誤|
|`Trace`|`資料表 'ItemTable' 載入完成 (3ms)`|每載入一個資料表時|
|`Trace`|`檢視 'QuestRewardView' 建置完成 (1ms)`|每建置一個檢視時。只在宣告了檢視的專案中留下|

載入 `Items` 工作表中有一個 `Price` 為 `2000000`、`Heroes` 工作表中有一個 `Level` 為 `high` 的 CSV 時，會留下如下的一筆 `Error` 日誌。

```
LoadAsync 失敗 (12ms，錯誤 2 個)
Excel 檔案 'GameItems' 的工作表 'Items'（記錄 ItemRecord，CSV 第 3 列）：欄 'Price' 的值 '2000000' 必須介於 '0' 與 '1000000' 之間。
Excel 檔案 'GameItems' 的工作表 'Heroes'（記錄 HeroRecord，CSV 第 3 列）：無法將欄 'Level' 的值 'high' 讀取為 int 型別。
```

- 每一行錯誤與例外狀況的 `Message` 相同。若是 `AggregateException`，`InnerExceptions` 中每個例外狀況各一行，在覆寫的 `Validate` 中擲回的例外狀況也會以其訊息留下一行。
- 即使有多個錯誤，也只呼叫日誌記錄器一次。
- 讀取委派被取消、錯誤全部是 `OperationCanceledException` 時，不會留下 `Error` 日誌，只會以 `Warning` 留下一行 `LoadAsync 取消 (12ms)`。取消與其他錯誤同時存在時，會全部寫入 `Error` 日誌。

要查看每個資料表所花的時間，請把日誌的最低層級調低為 `Trace`。訊息中的名稱是 TableSet 與 ViewSet 的參數名稱。

## 接下來閱讀

- 指向其他資料表之值的欄的檢查，在[資料表之間的參考驗證](./02-foreign-keys.md)中說明。
- 以載入的資料表預先建立查詢用資料結構的方法，在[定義檢視](./04-views.md)中說明。
- 在無法用檔案路徑讀取的環境中載入的範例，在[在 Unity 中使用](./06-unity.md)中說明。
- 把資料表註冊到 DI 容器來使用的方法，在 [DI 容器註冊](./07-dependency-injection.md)中說明。
- `StaticDataManager` 的成員在 [`StaticDataManager`](../reference/classes/StaticDataManager.md) 中說明。
- 建置時出現的 `SDPxxxx` 錯誤在[診斷代碼](../reference/diagnostics.md)中說明。

---

[目錄](../README.md)

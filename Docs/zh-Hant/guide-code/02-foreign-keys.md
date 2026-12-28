# 資料表之間的參考驗證

說明當一個工作表的欄指向另一個工作表的值時，如何宣告以檢查該值是否確實存在。檢查任務的獎勵道具 ID 是否存在於道具工作表，就是這樣的例子。

## 為何需要宣告

擷取工具一次只讀取一個工作表，因此不知道其他工作表的值。所以即使任務工作表填了不存在的道具 ID，擷取仍會成功。如果不做任何宣告，這個失誤要等到程式用該 ID 尋找道具而失敗時才會浮現。

在參考其他資料表的欄套用 `[ForeignKey]` 或 `[SwitchForeignKey]`，Sdp 就會在載入資料時檢查所有列的參考。只要有一個不符，載入就會失敗，並告知是哪個工作表的哪個值不符。

|Attribute|使用時機|
|-|-|
|`[ForeignKey]`|欄永遠指向同一個資料表時|
|`[SwitchForeignKey]`|指向的資料表隨同一記錄中另一欄的值而不同時|

## 宣告 `[ForeignKey]`

宣告讓[開始使用](../01-getting-started.md)的 `QuestRecord.RewardItemId` 指向道具的 `Id`。

```csharp
[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    string Title,
    [ForeignKey("ItemTable", "Id")] int RewardItemId);
```

|引數|意義|
|-|-|
|第一個 `"ItemTable"`|指向的資料表。填寫 **TableSet 的參數名稱**，不是資料表的型別名稱|
|第二個 `"Id"`|該資料表的記錄中所指向參數的名稱|

```csharp
public sealed partial record TableSet(
    ItemTable ItemTable,
    HeroTable HeroTable,
    QuestTable QuestTable);
```

如果把 TableSet 的參數宣告為 `ItemTable Items`，就寫成 `[ForeignKey("Items", "Id")]`。

可以指向的目標有以下條件。

- 指向的資料表必須在同一個 TableSet 中。
- 指向的欄必須是單一值。不能指向集合欄。
- 兩欄的型別必須相同。`int` 欄指向 `int` 欄。鍵為 `ItemId(int Value)` 這類強型別包裝的資料表，也可以用包裝所包住型別的欄來指向，這時以 `int` 欄指向。鍵為 enum 的資料表也可以用其他型別的欄指向，這種情況在[指向鍵為 enum 的資料表時](#指向鍵為-enum-的資料表時)中說明。
- 套用了 `[ForeignKey]` 的 `int` 欄不能指向可以沒有值的欄（`int?`）。相反地，`int?` 欄可以指向 `int` 欄，也可以指向 `int?` 欄。
- 指向的欄不必有 `[Key]`。名稱欄這類非鍵的欄也可以指向。外鍵檢查不需要索引。如果要在程式中用該欄快速尋找記錄，請在該資料表放置[索引](./01-record-and-table.md#以非鍵的欄尋找)。
- 也可以指向同一個資料表的欄。前置任務就是這樣的例子。
- 一個參數只能套用一個 `[ForeignKey]`。
- 只檢查放進 TableSet 的資料表的記錄。沒有放進 TableSet 的資料表，其記錄即使宣告有誤也不會出現錯誤。

## 檢查時機與失敗時

檢查分兩次進行。

|時機|檢查內容|失敗結果|
|-|-|-|
|建置專案時|宣告是否正確。資料表與欄的名稱、型別|建置因 `SDP` 開頭的錯誤而停止|
|以 `LoadAsync` 載入時|工作表填寫的值是否存在於所指向的資料表|擲回 `AggregateException`，`Current` 不變|

如果在 `Quests` 工作表的某一列填了道具工作表中沒有的 `9`，`LoadAsync` 會擲回 `AggregateException`。例外狀況的訊息以 `外鍵驗證失敗。` 開頭，不符的值逐一放在 `InnerExceptions` 中。

```
Excel 檔案 'GameItems' 的工作表 'Quests'：'ItemTable.Id' 中沒有 'QuestRecord.RewardItemId' 的值 '9'。
```

- 訊息以需要修正的 Excel 檔案與工作表的名稱開頭。
- 記錄中有套用 `[Key]` 的參數時，會像 `'QuestRecord[Id=2].RewardItemId'` 這樣一併顯示該列的鍵值。
- 不符的值有多個時，`InnerExceptions` 中每個值各有一個。
- 錯誤訊息依執行環境的顯示語言而定。本文件的範例為繁體中文。

```csharp
try
{
    await staticData.LoadAsync("./csv");
}
catch (AggregateException exception)
{
    var messages = exception.InnerExceptions
        .Select(inner => inner.Message)
        .ToList();
}
```

`messages` 是要顯示在畫面或編輯器視窗中的訊息。錯誤的內容 Sdp 已經寫入日誌，因此不在 `catch` 中再次寫入日誌。日誌的形式在[日誌](./03-load.md#日誌)中說明。

擷取工具不做這項檢查。要在提交資料之前找出不符的值，必須把擷取出的 CSV 實際載入一次。自動進行這件事的方法在[建置管線的設定方法](./05-build-pipeline.md)中說明。

## 可以沒有值的欄

```csharp
[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    string Title,
    [ForeignKey("ItemTable", "Id")] int RewardItemId,
    [NullString("-")][ForeignKey("QuestTable", "Id")] int? PrevQuestId);
```

沒有值的列不檢查，只檢查有值的列。`PrevQuestId` 是 `int?`，但所指向的 `Id` 欄可以是 `int`。

## 集合欄

```csharp
[StaticDataRecord("GameItems", "Heroes")]
public sealed partial record HeroRecord(
    int Id,
    string Name,
    [SingleColumnCollection(",")][ForeignKey("ItemTable", "Id")] ImmutableArray<int> StartItemIds);
```

每個元素都會檢查。寫在同一個儲存格的集合與分寫在多個儲存格的集合都一樣。

不符的元素會連同編號顯示在訊息中。如果 `StartItemIds` 儲存格填了 `2,7`，而道具工作表中沒有 `7`，就會顯示如下。編號從 0 起算。

```
Excel 檔案 'GameItems' 的工作表 'Heroes'：'ItemTable.Id' 中沒有 'HeroRecord.StartItemIds[1]' 的值 '7'。
```

也可以套用在元素可以沒有值的集合（`ImmutableArray<int?>`）上。沒有值的元素會跳過，只檢查有值的元素。

## 巢狀記錄的參數

巢狀記錄的參數也可以套用 `[ForeignKey]`。以下範例把怪物掉落的道具宣告為巢狀記錄的集合。

```csharp
public sealed record Drop(
    [ForeignKey("ItemTable", "Id")] int ItemId,
    int Rate);

[StaticDataRecord("GameItems", "Monsters")]
public sealed partial record MonsterRecord(
    [Key] int Id,
    string Name,
    [Length(3)] ImmutableArray<Drop> Drops);
```

`Monsters` 工作表的表頭依 `Drops[0].ItemId`、`Drops[0].Rate`、`Drops[1].ItemId` 的方式接續下去，並對每個 `ItemId` 儲存格進行檢查。告知不符之值的訊息會顯示與表頭相同的路徑。如果在 `Drops[2].ItemId` 儲存格填了道具工作表中沒有的 `9`，就會顯示如下。

```
Excel 檔案 'GameItems' 的工作表 'Monsters'：'ItemTable.Id' 中沒有 'MonsterRecord[Id=1].Drops[2].ItemId' 的值 '9'。
```

## 指向的資料表隨值而不同時

獎勵種類為道具時指向道具工作表、為貨幣時指向貨幣工作表，這樣的欄以 `[SwitchForeignKey]` 宣告。每個種類各套用一行。

```csharp
public enum RewardKind
{
    Item,
    Currency,
}

[StaticDataRecord("GameItems", "Rewards")]
public sealed partial record RewardRecord(
    [Key] int Id,
    RewardKind Kind,
    [SwitchForeignKey(nameof(Kind), "Item", "ItemTable", "Id")]
    [SwitchForeignKey(nameof(Kind), "Currency", "CurrencyTable", "Id")]
    int TargetId,
    int Amount);
```

|引數|意義|
|-|-|
|第一個 `nameof(Kind)`|條件欄。同一記錄中的參數名稱|
|第二個 `"Item"`|條件欄為這個值時套用這一行。以字串填寫，並依條件欄的型別讀取。enum 填成員名稱，數值填數值，`bool` 則是 `"true"` 或 `"false"`|
|第三個 `"ItemTable"`|此時指向的資料表。TableSet 的參數名稱|
|第四個 `"Id"`|該資料表的記錄中所指向參數的名稱|

`Rewards` 工作表如下時，到第 4 列為止都會通過，第 5 列會失敗，因為貨幣工作表中沒有 `9`。

|       | **A** | **B**    | **C**    | **D**  |
|-------|-------|----------|----------|--------|
| **1** | Id    | Kind     | TargetId | Amount |
| **2** | 1     | Item     | 1        | 10     |
| **3** | 2     | Currency | 1        | 500    |
| **4** | 3     | Item     | 2        | 1      |
| **5** | 4     | Currency | 9        | 100    |

```
Excel 檔案 'GameItems' 的工作表 'Rewards'：'CurrencyTable.Id' 中沒有 'RewardRecord[Id=4].TargetId' 的值 '9'（欄 'Kind' 的值為 'Currency' 時）。
```

條件欄的值與任何一行都不符的列也會失敗。如果在 `RewardKind` 新增 `Exp`，而 `[SwitchForeignKey]` 維持不變，`Kind` 為 `Exp` 的列就會顯示如下。

```
Excel 檔案 'GameItems' 的工作表 'Rewards'：'RewardRecord[Id=5].TargetId'：沒有與欄 'Kind' 的值 'Exp' 相符的 [SwitchForeignKey] 條件。
```

- 同一個參數上套用的 `[SwitchForeignKey]` 必須全部使用相同的條件欄。
- 同一個條件值不能寫兩次。
- 同一個參數不能同時套用 `[ForeignKey]` 與 `[SwitchForeignKey]`。
- 套用了 `[SwitchForeignKey]` 的 `int` 欄也可以指向可以沒有值的欄（`int?`）。所指向欄的值為空白的列，不列入尋找的對象。

## 指向鍵為 enum 的資料表時

鍵宣告為 enum 的資料表，除了相同 enum 型別的欄之外，也可以用數值欄與 `string` 欄指向。外鍵欄的儲存格，讀取規則與所指向欄的儲存格相同。鍵欄接受成員名稱與數值，因此指向鍵的欄同樣兩者都接受。

```csharp
public enum SkillId
{
    Fireball = 1001,
    Heal = 1002,
}

[StaticDataRecord("GameItems", "Skills")]
public sealed partial record SkillRecord(
    [Key] SkillId Id,
    string Name);

[StaticDataRecord("GameItems", "SkillBooks")]
public sealed partial record SkillBookRecord(
    int Id,
    [ForeignKey("SkillTable", "Id")] SkillId Skill,
    [ForeignKey("SkillTable", "Id")] int SkillNumber,
    [ForeignKey("SkillTable", "Id")] string SkillName);
```

|欄的型別|儲存格填寫的值|尋找方式|
|-|-|-|
|`SkillId`|`Heal` 或 `1002`|以與 enum 鍵儲存格相同的規則讀取儲存格，再尋找相同的 enum 值。也可以填寫 `1003` 這類未宣告為成員的數值|
|`int`|`1002`|尋找數值相同的 enum 值。欄的型別必須與 enum 的基礎型別相同。如果宣告為 `enum SkillId : byte`，就以 `byte` 欄指向|
|`string`|`Heal` 或 `1002`|以與 enum 鍵儲存格相同的規則讀取儲存格，再尋找該 enum 值。成員名稱連大小寫都必須相同。`string` 欄在擷取時接受任何文字，值是否正確則在載入時檢查|

如果在 `SkillBooks` 工作表的 `SkillName` 儲存格填了技能工作表中沒有的 `Meteor`，就會顯示如下。

```
Excel 檔案 'GameItems' 的工作表 'SkillBooks'：'SkillTable.Id' 中沒有 'SkillBookRecord.SkillName' 的值 'Meteor'。
```

- 在 `[SwitchForeignKey]` 中，每一行所指向鍵的型別可以不同。`int TargetId` 一欄可以同時指向鍵為 `int` 的道具資料表與鍵為 enum 的技能資料表。
- 鍵為 `SkillKey(SkillId Value)` 這類包住 enum 的強型別包裝的資料表也一樣。可以用 `SkillKey` 欄、`SkillId` 欄、數值欄、`string` 欄指向，儲存格填寫的值也與上表相同。
- 當作鍵使用的 enum，必須像 `Fireball = 1001` 這樣為每個成員寫上值。不寫值的話，一旦新增成員或調整成員順序，數值就會改變，工作表中填寫的數值會指向其他成員。只要有成員沒有值，專案建置就會因 `SDP0037` 錯誤而停止。

### 指向非鍵的 enum 欄時

像宣告為 `[Key] int Id, SkillId Skill` 的記錄中的 `Skill` 這樣，非鍵的 enum 欄也可以指向。這一欄的儲存格只填寫成員名稱，因此指向它的欄也填寫成員名稱。只有數值欄才填寫成員的數值。

|欄的型別|儲存格填寫的值|原因|
|-|-|-|
|`SkillId`|`Heal`|規則與所指向欄的儲存格相同，因此只能填成員名稱|
|`int`|`1002`|數值欄不能填名稱，因此填寫成員的數值。所指向的欄中必須有該數值對應的成員|
|`string`|`Heal`|規則與所指向欄的儲存格相同，因此只能填成員名稱。不能填 `1002`|

- 要用數值欄指向的 enum，必須像 `Fireball = 1001` 這樣為每個成員寫上值。只要有成員沒有值，專案建置就會因 `SDP0233` 錯誤而停止。`SkillId` 欄與 `string` 欄以名稱指向，因此也可以指向沒有寫值的 enum。
- `string` 欄只有在所指向的欄有 `[Key]` 時才接受數值。即使所指向的欄是指向鍵的外鍵欄，因而裡面有 `1003` 這類數值，也只接受成員名稱。要以數值指向，就直接指向鍵所在的資料表。
- 如果另有記錄把 `SkillId` 當作 `[Key]` 使用，`SkillId` 型別的外鍵欄在擷取時也接受數值。這是因為擷取工具不知道外鍵指向哪一欄。所指向的欄中是否有該數值對應的成員，則在載入時檢查。

## 接下來閱讀

- 兩個 Attribute 的所有引數與條件值的填寫格式，在 [`[ForeignKey]`](../reference/attributes/ForeignKey.md) 與 [`[SwitchForeignKey]`](../reference/attributes/SwitchForeignKey.md) 中說明。
- 建置專案時出現的 `SDP` 錯誤的意義與修正方法，在[診斷代碼](../reference/diagnostics.md)中說明。
- `LoadAsync` 與 `Current` 在[載入與查詢](./03-load.md)中說明。
- 資料人員遇到這個錯誤時閱讀的文件是[擷取並確認資料](../guide-data/02-extract.md)。

---

[目錄](../README.md)

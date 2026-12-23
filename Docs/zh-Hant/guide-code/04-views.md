<!-- source: Docs/ko/guide-code/04-views.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 定義檢視

**檢視**是用來存放查詢用資料的類別，這些資料由多個資料表組合或加工而成。Sdp 每次載入資料時都會建置一次檢視，程式只從建置好的檢視查詢。本文件說明宣告與使用檢視的方法。

## 使用檢視的情況

程式經常需要把多個工作表組合起來的結果。

- 把任務的獎勵道具發給完成該任務的使用者
- 查詢由多個資料表組合後加總，或只挑出符合條件者的資料

這類結果不必每次查詢都重新搜尋，而是存放在繼承 `StaticDataView` 的檢視中。Sdp 在 `LoadAsync` 中載入並驗證所有資料表之後才建置檢視，因此檢視只會讀取驗證完成的資料表。

![建置檢視的時機。依載入資料表、建置檢視、替換 Current 的順序進行。](./images/view-load-flow.svg)

## 範例的記錄

沿用[開始使用](../01-getting-started.md)的 `GameItems`。`QuestRecord` 的 `RewardItemId` 已套用 `[ForeignKey]`。Sdp 在載入時會檢查獎勵道具是否確實存在於 `Items` 工作表。`[ForeignKey]` 在[資料表之間的參考驗證](./02-foreign-keys.md)中說明。

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    [Range(0, 1_000_000)] int Price,
    ItemCategory Category);

[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    [RegularExpression(@"^.{1,50}$")] string Title,
    [ForeignKey("ItemTable", "Id")] int RewardItemId);
```

## 宣告檢視

檢視繼承 `StaticDataView<TableSet>`，並具有接收一個 TableSet 的建構函式。建構函式結束時，檢視必須處於可以立即查詢的狀態，因此查詢要用的索引與集合全都在建構函式中建立。

以下是把任務與獎勵道具組合起來的檢視。

```csharp
using Sdp.Table;
using Sdp.View;

public sealed partial record QuestReward(QuestRecord Quest, ItemRecord RewardItem);

public partial class QuestRewardView(GameStaticData.TableSet tables)
    : StaticDataView<GameStaticData.TableSet>(tables)
{
    private readonly UniqueIndex<int, QuestReward> byQuestId = Build(tables);

    public QuestReward Get(int questId)
    {
        return byQuestId.Get(questId);
    }

    private static UniqueIndex<int, QuestReward> Build(GameStaticData.TableSet tableSet)
    {
        var rewards = new List<QuestReward>();
        foreach (var quest in tableSet.QuestTable.Records)
        {
            var rewardItem = tableSet.ItemTable.Get(quest.RewardItemId);
            rewards.Add(new QuestReward(quest, rewardItem));
        }

        return new UniqueIndex<int, QuestReward>(rewards, reward => reward.Quest.Id);
    }
}
```

- **`partial`** 一定要加。原始碼產生器會把以 TableSet 建置檢視的程式碼附加到檢視上。
- 建構函式**只放一個，也就是接收一個 TableSet 的建構函式**。原始碼產生器產生的程式碼會呼叫這個建構函式。
- 寫成型別引數的 TableSet 必須與 `GameStaticData` 的 TableSet 相同。
- 檢視中只以 `readonly` 放置已建立完成的索引與集合。不放載入之後會變動的值。
- `QuestReward` 只是檢視傳回結果的形狀。由於不是從工作表讀取的記錄，不套用 `[StaticDataRecord]`。
- `UniqueIndex` 在[新增記錄與資料表](./01-record-and-table.md)中說明。

## 註冊到 ViewSet

`GameStaticData` 要建置的檢視寫成 **ViewSet** 記錄的參數。ViewSet 的形狀與 TableSet 相同。要繼承的型別改成有兩個型別引數的 `StaticDataManager<TableSet, ViewSet>`。

```diff
-    : StaticDataManager<GameStaticData.TableSet>(logger)
+    : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>(logger)
```

連 ViewSet 一併宣告後的樣子如下。

```csharp
using Microsoft.Extensions.Logging;
using Sdp.Manager;

public partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);

    public sealed partial record ViewSet(
        QuestRewardView QuestRewardView);
}
```

- ViewSet 也以 `partial record` 宣告。
- ViewSet 的參數不宣告為 nullable。載入完成時，所有檢視都已建置完成。
- 檢視與 ViewSet 必須和 `GameStaticData` 在同一個專案中。
- 新增檢視時，宣告一個檢視類別，並在 ViewSet 新增一行參數。
- 如果把檢視讀取的資料表從 TableSet 移除，該檢視就無法編譯。移除資料表時，請一併移除讀取該資料表的檢視程式碼與 ViewSet 的參數。
- 不需要檢視的專案，照樣使用只有一個型別引數的 `StaticDataManager<TableSet>`。

檢視或 ViewSet 的宣告不符合上述規則時，專案建置會因 `SDP` 開頭的錯誤而停止。各錯誤的意義與修正方法在[診斷代碼](../reference/diagnostics.md)中說明。

## 從檢視查詢

有了 ViewSet，`Current` 就會變成資料表與檢視的組合。資料表從 `Current.Tables` 取出，檢視從 `Current.Views` 取出。

```csharp
var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
await staticData.LoadAsync("./csv");

var current = staticData.Current;

var reward = current.Views.QuestRewardView.Get(2);
Console.WriteLine($"{reward.Quest.Title}: {reward.RewardItem.Name}");

Console.WriteLine(current.Tables.HeroTable.Records.Length);
```

```
Forge a Sword: Sword
2
```

- 如果是從只有一個型別引數的 `StaticDataManager` 改過來，請把原本寫成 `Current.ItemTable` 的地方改成 `Current.Tables.ItemTable`。
- 在一項工作中同時使用資料表與檢視時，請像上面一樣把 `Current` 只取一次存入變數，再從中取出。原因在[載入與查詢](./03-load.md)中說明。

## 重新載入時

再次呼叫 `LoadAsync` 時，Sdp 會載入新的資料表，並以這些資料表重新建置所有檢視。不需要另外撰寫更新檢視的程式碼。

- 資料表與檢視作為一個組合一起替換。不會出現新資料表與舊檢視混在一起的瞬間。
- 在載入、驗證、檢視建置全部完成之前，`Current` 是舊的組合。
- 不論在哪個步驟失敗，`Current` 都不會改變，仍然可以查詢舊資料。

## 在檢視進行的驗證

建置檢視之後如果有需要確認的事項，請覆寫 `Validate`。Sdp 在建置檢視之後會立刻呼叫該檢視的 `Validate`。確認的內容不符時，在 `Validate` 中擲回例外狀況。

以下範例在一個道具重複成為兩個任務的獎勵時讓載入失敗。從檢視已建立的 `byQuestId` 逐一取出每個任務的獎勵來確認。

```csharp
public partial class QuestRewardView(GameStaticData.TableSet tables)
    : StaticDataView<GameStaticData.TableSet>(tables)
{
    // byQuestId、Get、Build 與前面的宣告相同。

    protected override void Validate()
    {
        var rewardByItemId = new Dictionary<int, QuestReward>();
        foreach (var quest in Tables.QuestTable.Records)
        {
            var reward = byQuestId.Get(quest.Id);
            var isFirst = rewardByItemId.TryAdd(reward.RewardItem.Id, reward);
            if (!isFirst)
            {
                var first = rewardByItemId[reward.RewardItem.Id];
                throw new InvalidOperationException($"道具 '{reward.RewardItem.Name}' 同時是任務 '{first.Quest.Title}' 與任務 '{reward.Quest.Title}' 的獎勵。");
            }
        }
    }
}
```

- 建構函式接收的 TableSet，也可以像上面的範例一樣，在檢視中以 `Tables` 屬性讀取。
- 在建構函式中擲回的例外狀況與在 `Validate` 中擲回的例外狀況，處理方式完全相同。

### 失敗時

即使一個檢視失敗，Sdp 仍會嘗試把其餘檢視建置到底。然後把失敗檢視的例外狀況集中到一個 `AggregateException`，從 `LoadAsync` 擲回。這樣可以減少修正一個錯誤後重新執行，又遇到其他檢視錯誤的情況。

在 `Quests` 工作表把 `First Steps` 的 `RewardItemId` 改成 `2` 再載入，例外狀況的 `Message` 如下。

```
One or more views failed to build. (QuestRewardView { Error = 道具 'Sword' 同時是任務 'First Steps' 與任務 'Forge a Sword' 的獎勵。, Sheets = [GameItems.Items, GameItems.Quests] })
```

- 前半是 Sdp 的訊息，一組括號代表一個失敗的檢視。檢視的類別名稱之後是 `Error` 與 `Sheets`。
- `Error` 是檢視擲回的例外狀況訊息。為了方便找出要修正的資料，請把哪裡出錯寫在檢視擲回的例外狀況訊息中。
- `Sheets` 是該檢視讀取的工作表，以 `Excel 檔案名稱.工作表名稱` 的形式列出。只會列出在檢視類別的程式碼中像 `tables.ItemTable` 這樣直接寫出的資料表的工作表。如果把 TableSet 傳給其他類別的方法，由那邊讀取資料表，該資料表的工作表就不會列出。
- `InnerExceptions` 中每個失敗的檢視各有一個例外狀況。檢視擲回的原始例外狀況是該例外狀況的 `InnerException`。
- 檢視的建構函式與 `Validate` 只在載入時執行。要在提交變更的資料之前發現失敗，請加入實際載入 CSV 的測試。方法在[建置管線的設定方法](./05-build-pipeline.md)中說明。

## 接下來閱讀

- `LoadAsync` 的步驟與 `Current` 的用法，在[載入與查詢](./03-load.md)中說明。
- 檢視與 `StaticDataManager` 的所有成員，在 [`StaticDataView`](../reference/classes/StaticDataView.md) 與 [`StaticDataManager`](../reference/classes/StaticDataManager.md) 中說明。
- 把檢視註冊到 DI 容器來使用的方法，在 [DI 容器註冊](./07-dependency-injection.md)中說明。
- 索引在 [`UniqueIndex`](../reference/classes/UniqueIndex.md) 中說明。

---

[目錄](../README.md)

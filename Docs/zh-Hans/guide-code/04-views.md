<!-- source: Docs/ko/guide-code/04-views.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 定义视图

**视图**是一个类，用来保存把多个表关联或加工后得到的查询用数据。Sdp 每次加载数据时构建一次视图，程序只在构建好的视图中查询。本文档说明声明和使用视图的方法。

## 使用视图的场合

程序中经常需要把多个工作表关联起来的结果。

- 向完成任务的用户发放该任务的奖励道具时
- 关联多个表求合计，或者查询只挑出符合条件项的数据时

这样的结果不必每次查询都重新搜索，而是保存在继承 `StaticDataView` 的视图中。Sdp 在 `LoadAsync` 中加载并验证完所有表之后构建视图。所以视图只读取验证完毕的表。

![构建视图的时机。按表加载、视图构建、Current 替换的顺序进行。](./images/view-load-flow.svg)

## 示例的记录

沿用[入门](../01-getting-started.md)的 `GameItems`。`QuestRecord` 的 `RewardItemId` 上已使用了 `[ForeignKey]`。Sdp 在加载时检查奖励道具是否确实在 `Items` 工作表中。`[ForeignKey]` 在[验证表之间的引用](./02-foreign-keys.md)中说明。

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

## 声明视图

视图继承 `StaticDataView<TableSet>`，并设置一个接收一个 TableSet 的构造函数。构造函数结束时，视图必须处于可以立即查询的状态。所以查询要用的索引和集合全部在构造函数中创建。

下面是把任务和奖励道具关联起来的视图。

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

- **`partial`** 必须加上。源生成器会把用 TableSet 构建视图的代码追加到视图上。
- **构造函数只设置接收一个 TableSet 的那一个**。源生成器生成的代码会调用这个构造函数。
- 作为类型实参填写的 TableSet 必须与 `GameStaticData` 的 TableSet 相同。
- 视图中只以 `readonly` 保存已构建好的索引和集合。不保存加载之后会改变的值。
- `QuestReward` 只是视图返回结果的形状。它不是从工作表读取的记录，所以不使用 `[StaticDataRecord]`。
- `UniqueIndex` 在[添加记录和表](./01-record-and-table.md)中说明。

## 注册到 ViewSet

`GameStaticData` 要构建的视图写成 **ViewSet** 记录的参数。ViewSet 与 TableSet 形式相同。要继承的类型改为有两个类型实参的 `StaticDataManager<TableSet, ViewSet>`。

```diff
-    : StaticDataManager<GameStaticData.TableSet>(logger)
+    : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>(logger)
```

加上 ViewSet 之后的声明如下。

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

- ViewSet 也声明为 `partial record`。
- ViewSet 的参数不声明为 nullable。加载完成时所有视图都已构建好。
- 视图和 ViewSet 必须与 `GameStaticData` 在同一个项目中。
- 添加视图时，声明一个视图类，并在 ViewSet 中添加一行参数。
- 把视图读取的表从 TableSet 中去掉，该视图就无法编译。去掉表时，要把读取该表的视图的代码和 ViewSet 的参数一并去掉。
- 不需要视图的项目照旧使用只有一个类型实参的 `StaticDataManager<TableSet>`。

视图或 ViewSet 的声明不符合上述规则时，项目生成会因以 `SDP` 开头的错误而停止。各错误的含义和修复方法在[诊断代码](../reference/diagnostics.md)中说明。

## 在视图中查询

设置 ViewSet 后，`Current` 变为表和视图的组合。表从 `Current.Tables` 中取出，视图从 `Current.Views` 中取出。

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

- 如果是从只有一个类型实参的 `StaticDataManager` 迁移过来的，把原来写成 `Current.ItemTable` 的地方改为 `Current.Tables.ItemTable`。
- 在一次处理中同时使用表和视图时，像上面那样把 `Current` 只读取一次存入变量，再从中取出。原因在[加载和查询](./03-load.md)中说明。

## 重新加载时

再次调用 `LoadAsync` 时，Sdp 加载新的表，并用这些表重新构建全部视图。不需要另外编写更新视图的代码。

- 表和视图作为一个组合整体替换。不会出现新表和旧视图混在一起的时刻。
- 在加载、验证和视图构建全部完成之前，`Current` 是旧的组合。
- 无论在哪一步失败，`Current` 都不会改变。旧数据可以照常查询。

## 在视图中进行的验证

构建视图之后有需要确认的内容时，重写 `Validate`。Sdp 在构建视图之后立即调用该视图的 `Validate`。确认的内容不符时在 `Validate` 中引发异常。

下面的示例在一个道具同时是两个任务的奖励时让加载失败。它从视图构建好的 `byQuestId` 中逐个取出任务的奖励来确认。

```csharp
public partial class QuestRewardView(GameStaticData.TableSet tables)
    : StaticDataView<GameStaticData.TableSet>(tables)
{
    // byQuestId、Get、Build 与前面的声明相同。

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
                throw new InvalidOperationException($"道具 '{reward.RewardItem.Name}' 同时是任务 '{first.Quest.Title}' 和任务 '{reward.Quest.Title}' 的奖励。");
            }
        }
    }
}
```

- 构造函数收到的 TableSet，也可以像上面的示例那样在视图中通过 `Tables` 属性读取。
- 构造函数中引发的异常和 `Validate` 中引发的异常以同样的方式处理。

### 失败时

一个视图失败了，Sdp 也会把其余的视图构建到底。然后把失败视图的异常汇集到一个 `AggregateException` 中，由 `LoadAsync` 引发。这样可以减少修复一个错误后重新运行、又遇到其他视图新错误的情况。

在 `Quests` 工作表中把 `First Steps` 的 `RewardItemId` 改为 `2` 再加载，异常的 `Message` 如下。

```
一个或多个视图构建失败。 (QuestRewardView { Error = 道具 'Sword' 同时是任务 'First Steps' 和任务 'Forge a Sword' 的奖励。, Sheets = [GameItems.Items, GameItems.Quests] })
```

- 开头部分是 Sdp 的消息，一个括号对应一个失败的视图。视图的类名后面是 `Error` 和 `Sheets`。
- `Error` 是视图引发的异常的消息。为了便于找到要修改的数据，要把出了什么问题写进视图引发的异常消息中。
- `Sheets` 是该视图读取的工作表，以 `Excel 文件名.工作表名` 的形式写出。只会出现视图类的代码中像 `tables.ItemTable` 这样直接写出的表的工作表。如果把 TableSet 传给其他类的方法，由那边读取表，该表的工作表就不会出现。
- `InnerExceptions` 中每个失败的视图各有一个异常。视图引发的原始异常是该异常的 `InnerException`。
- 视图的构造函数和 `Validate` 只在加载时执行。要在提交改动后的数据之前发现失败，需要设置一个加载实际 CSV 的测试。方法在[生成管道的配置方法](./05-build-pipeline.md)中说明。

## 接下来阅读

- `LoadAsync` 的步骤和使用 `Current` 的方法，在[加载和查询](./03-load.md)中说明。
- 视图和 `StaticDataManager` 的全部成员，在 [`StaticDataView`](../reference/classes/StaticDataView.md) 和 [`StaticDataManager`](../reference/classes/StaticDataManager.md) 中说明。
- 把视图注册到 DI 容器中使用的方法，在[注册到 DI 容器](./07-dependency-injection.md)中说明。
- 索引在 [`UniqueIndex`](../reference/classes/UniqueIndex.md) 中说明。

---

[目录](../README.md)

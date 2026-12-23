<!-- source: Docs/ko/guide-code/04-views.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Defining views

A **view** is a class that holds lookup data made by combining or processing several tables. Sdp builds each view once every time it loads the data, and the program only does lookups in the views that are already built. This document explains how to declare and use views.

## When to use a view

A program often needs the result of combining several sheets.

- When you give a user who completed a quest the reward item of that quest
- When you look up data that combines several tables to make a total or to select only the entries that meet a condition

Instead of searching again at each lookup, keep such a result in a view derived from `StaticDataView`. In `LoadAsync`, Sdp loads and validates all the tables and then builds the views. So a view reads only tables that have passed validation.

![When views are built. The order is table load, view build, and then Current replacement.](./images/view-load-flow.svg)

## Records of the example

The example continues `GameItems` from [Getting started](../01-getting-started.md). `RewardItemId` of `QuestRecord` has `[ForeignKey]`. At load, Sdp checks that the reward item really is in the `Items` sheet. [Validating references between tables](./02-foreign-keys.md) explains `[ForeignKey]`.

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

## Declaring a view

A view derives from `StaticDataView<TableSet>` and has a constructor that takes one TableSet. When the constructor ends, the view must be ready for lookups. So make all the indexes and collections for lookups in the constructor.

This view combines quests and their reward items.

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

- You must add **`partial`**. The source generator adds the code that builds the view from the TableSet to the view.
- Give the view **only one constructor, which takes one TableSet**. The code that the source generator generates calls this constructor.
- The TableSet that you write as the type argument must be the same as the TableSet of `GameStaticData`.
- In the view, keep only finished indexes and collections, as `readonly`. Do not keep values that change after the load.
- `QuestReward` is only the shape of the result that the view returns. It is not a record read from a sheet, so do not add `[StaticDataRecord]` to it.
- [Adding records and tables](./01-record-and-table.md) explains `UniqueIndex`.

## Registering in the ViewSet

Write the views that `GameStaticData` builds as parameters of the **ViewSet** record. The ViewSet has the same shape as the TableSet. Change the type that it derives from to `StaticDataManager<TableSet, ViewSet>`, which has two type arguments.

```diff
-    : StaticDataManager<GameStaticData.TableSet>(logger)
+    : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>(logger)
```

With the ViewSet declared, the code is as follows.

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

- Declare the ViewSet as a `partial record` too.
- Do not declare the parameters of the ViewSet as nullable. When the load ends, all the views are built.
- The views and the ViewSet must be in the same project as `GameStaticData`.
- To add a view, declare one view class and add one parameter line to the ViewSet.
- If you remove a table that a view reads from the TableSet, that view does not compile. When you remove a table, also remove the code of the views that read it and their parameters in the ViewSet.
- A project that does not need views continues to use `StaticDataManager<TableSet>`, which has one type argument.

If the declaration of a view or the ViewSet does not follow the rules above, the build fails with an error that starts with `SDP`. [Diagnostic codes](../reference/diagnostics.md) explains the meaning of each error and how to fix it.

## Lookup in a view

With a ViewSet, `Current` becomes a set of tables and views. Get tables from `Current.Tables` and views from `Current.Views`.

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

- If you moved from the `StaticDataManager` with one type argument, change each place where you wrote `Current.ItemTable` to `Current.Tables.ItemTable`.
- When one task uses tables and views together, read `Current` into a variable only once and get them from it, as above. [Load and lookup](./03-load.md) explains the reason.

## When the data is reloaded

When you call `LoadAsync` again, Sdp loads the new tables and builds all the views again from those tables. You do not need code that updates the views separately.

- The tables and the views are replaced as one set. At no moment do new tables appear mixed with old views.
- Until the load, the validation, and the view build are all complete, `Current` is the old set.
- If any step fails, `Current` does not change. You can still look up the old data.

## Validation in a view

If there is something to check after the view is built, override `Validate`. Sdp calls `Validate` of a view immediately after it builds that view. If what you checked is not correct, throw an exception in `Validate`.

This example makes the load fail when one item is the reward of two quests. It gets the reward of each quest from the `byQuestId` that the view built and checks it.

```csharp
public partial class QuestRewardView(GameStaticData.TableSet tables)
    : StaticDataView<GameStaticData.TableSet>(tables)
{
    // byQuestId, Get, and Build are the same as in the earlier declaration.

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
                throw new InvalidOperationException($"Item '{reward.RewardItem.Name}' is a reward of both quest '{first.Quest.Title}' and quest '{reward.Quest.Title}'.");
            }
        }
    }
}
```

- Inside the view, you can also read the TableSet that the constructor received through the `Tables` property, as in the example above.
- An exception thrown in the constructor and an exception thrown in `Validate` are handled in the same way.

### When a view fails

If one view fails, Sdp still tries to build the remaining views to the end. Then it collects the exceptions of the failed views in one `AggregateException` and throws it from `LoadAsync`. This makes it less common to run into a new error from another view after you fix one error and run again.

If you change the `RewardItemId` of `First Steps` to `2` in the `Quests` sheet and load, the `Message` of the exception is as follows.

```
One or more views failed to build. (QuestRewardView { Error = Item 'Sword' is a reward of both quest 'First Steps' and quest 'Forge a Sword'., Sheets = [GameItems.Items, GameItems.Quests] })
```

- The first part is the message of Sdp, and each pair of parentheses is one failed view. `Error` and `Sheets` come after the class name of the view.
- `Error` is the message of the exception that the view threw. To make the data to fix easy to find, write what is wrong in the message of the exception that the view throws.
- `Sheets` lists the sheets that the view reads, written as `workbook name.sheet name`. It shows only the sheets of tables that the code of the view class names directly, as in `tables.ItemTable`. If you pass the TableSet to a method of another class and that method reads a table, the sheet of that table is not shown.
- `InnerExceptions` has one exception for each failed view. The original exception that the view threw is the `InnerException` of that exception.
- The constructor and `Validate` of a view run only at load. To find a failure before you submit changed data, add a test that loads the real CSV. [Setting up a build pipeline](./05-build-pipeline.md) explains how.

## What to read next

- [Load and lookup](./03-load.md) explains the steps of `LoadAsync` and how to use `Current`.
- [`StaticDataView`](../reference/classes/StaticDataView.md) and [`StaticDataManager`](../reference/classes/StaticDataManager.md) explain all the members of views and `StaticDataManager`.
- [Registering with a DI container](./07-dependency-injection.md) explains how to register views in a DI container and use them.
- [`UniqueIndex`](../reference/classes/UniqueIndex.md) explains indexes.

---

[Contents](../README.md)

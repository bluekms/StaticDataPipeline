# Load and lookup

This document explains how to load the extracted CSV in your program and how to look up tables. It also covers how to reload the data and what happens when a load fails.

The examples continue `GameItems` from [Getting started](../01-getting-started.md).

## StaticDataManager and TableSet

A type derived from `StaticDataManager<TableSet>` performs the load. Write the tables to load as parameters of the **TableSet** record.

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

If the declaration does not follow the rules below, an error occurs when you build the project.

- Declare the type derived from `StaticDataManager` as `partial`.
- Declare the TableSet as a record and add `partial`.
- Do not add `?` to the table parameters of the TableSet. Sdp always loads all the tables written in the TableSet.
- Declare the TableSet and the tables in the same project as the type derived from `StaticDataManager`.

The `ILogger` that you pass to the constructor records the time that the load takes. [Logs](#logs) explains what is recorded.

## LoadAsync

There are two forms of `LoadAsync`.

|Form|Where to use it|
|-|-|
|`LoadAsync(string csvDir)`|Where the CSV folder can be read by file path. Servers and PC programs belong here|
|`LoadAsync(Func<string, Task<string>> readCsvAsync)`|Where files cannot be read by file path. StreamingAssets on Unity Android and downloaded data belong here|

If you pass a folder path, Sdp reads `{file}.{sheet}.csv` for each table from that folder.

```csharp
var staticData = new GameStaticData(logger);
await staticData.LoadAsync("./csv");
```

The read delegate takes a CSV file name and returns the contents of that file. Sdp passes only a file name such as `GameItems.Items.csv`, and the delegate decides where and how to read that file.

```csharp
await staticData.LoadAsync(fileName => File.ReadAllTextAsync(Path.Combine("./csv", fileName)));
```

- Sdp calls the delegate once for each file.
- All the calls occur on the thread that called `LoadAsync`. The parsing and the checks after the read run without returning to that thread.
- [Using Sdp in Unity](./06-unity.md) explains an example for Unity.

## Load order

`LoadAsync` reads and checks all the new data, and then atomically replaces `Current`.

![Load order. When the load passes the CSV read and checks of each table, the foreign key check, and StaticDataManager.Validate in turn, Current is replaced. If any one of the three steps fails, Current stays as it is.](./images/load-flow.svg)

|Step|What it does|
|-|-|
|1|For each table of the TableSet, reads the CSV and makes records. Checks the conditions of the columns, such as the type, `[Range]`, and `[RegularExpression]`, checks `[Key]` for duplicates, and calls `Validate` of the table|
|2|When all the tables are loaded, checks that the values of the columns with `[ForeignKey]` are in the tables that they point to|
|3|Calls `Validate` if you overrode it in the type derived from `StaticDataManager`|
|4|Atomically replaces `Current` with the new TableSet and writes the elapsed time to the log. A reader gets either the old TableSet or the new TableSet as a whole|

- Step 1 loads the tables asynchronously at the same time. Sdp starts the reads of all the tables first and then waits for them together. So the load of the other tables does not stop while the file of one table is read.
- If one table fails, Sdp still loads the remaining tables to the end. So if several tables fail, you also see all the errors at once.
- Sdp checks the conditions of the columns both when it extracts the CSV and when it loads. Even if the CSV changed after extraction, the load still catches a wrong value.

[Validating references between tables](./02-foreign-keys.md) explains how to declare foreign keys, and [Adding records and tables](./01-record-and-table.md) explains `Validate` of a table.

### Validation that looks at several tables together

Write a rule that must look at several tables together in `Validate` of the type derived from `StaticDataManager`. It receives a TableSet that has already passed the foreign key check, so you can use the value of a column with `[ForeignKey]` to find a record of another table. The example below is the rule that an item whose price is 0 cannot be a quest reward. In this project, `RewardItemId` has `[ForeignKey("ItemTable", "Id")]`.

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
                throw new InvalidOperationException($"Reward item {reward.Id} of quest {quest.Id} has a price of 0 and cannot be used as a reward.");
            }
        }
    }
}
```

If the data breaks the rule, throw an exception in `Validate`. The exception propagates unchanged to the caller of `LoadAsync`, and `Current` is not replaced.

## Lookup with Current

Get the loaded tables from `Current`. **Read `Current` only once, keep it in a variable, and get the tables from that variable.**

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

Each time you read `Current`, it returns the TableSet of that moment. If the data is reloaded between two reads, you get two different TableSets.

```csharp
// If the data is reloaded between these two lines, questTable has the old data and itemTable has the new data.
var questTable = staticData.Current.QuestTable;
var itemTable = staticData.Current.ItemTable;
```

![Comparison of reading Current only once and reading it for each table. When it is read only once, task A gets QuestTable and ItemTable from the TableSet that it received then, so both tables have the old data even if the data is reloaded during the work. Task B, which starts after the reload, has the new data in both tables. When it is read for each table, task A has the old data in the QuestTable that it received before the reload and the new data in the ItemTable that it received after it.](./images/current-read-once.svg)

- This is also the reason why `GameStaticData` has no separate properties such as `ItemTable`. If you read a property twice, you read `Current` twice.
- A TableSet that you received once, and the tables and records in it, do not change. Several threads can read them at the same time.
- `Current` is `null` before the first load ends. No property tells you that the load has ended, so start lookups after the first `LoadAsync` ends.

In a project that also declares views, `Current` is divided into `Current.Tables` and `Current.Views`. [Defining views](./04-views.md) explains this.

## Reloading

To reload the data, call `LoadAsync` one more time.

```csharp
await staticData.LoadAsync("./csv");
```

- Sdp replaces `Current` after the load and the checks of the new data are all complete. Until then `Current` returns the old data, so you do not need to stop the service.
- **If a reload fails, `Current` keeps the old data.** Even if wrong data is submitted, the program continues to work with the last data that loaded successfully.

If you call `LoadAsync` of the same object again before `LoadAsync` ends, the later call fails with `InvalidOperationException`. The load that started first continues.

```
LoadAsync is already in progress; concurrent loads are not supported.
```

## When a load fails

If the load fails, `LoadAsync` throws an exception. The exception depends on the step that failed.

|Where it failed|Exception|Start of the exception message|
|-|-|-|
|Table load|`AggregateException`|`One or more tables failed to load.`|
|Foreign key check|`AggregateException`|`FK validation failed.`|
|Overridden `Validate`|The exception thrown in `Validate`|The message that you wrote|

The `Message` of the `AggregateException` is the message above followed by the messages of the inner exceptions in parentheses. Each error has its own entry in `InnerExceptions`. For a table load there is one for each table that failed, and for the foreign key check there is one for each value that is not in the table that it points to. The error for a table that has no CSV file is `FileNotFoundException`.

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

`messages` holds the messages to show on the screen or in an editor window. If you load a CSV in which one `Price` of the `Items` sheet is `2000000`, the list contains this one message.

```
Sheet 'Items' of workbook 'GameItems' (record ItemRecord, CSV row 3): Value '2000000' in column 'Price' must be between '0' and '1000000'.
```

- The error points to the workbook and the sheet, which are the place to fix, not to the CSV file. The row is the row number in the CSV, and the header is row 1.
- `LoadAsync` reports only the first error that it encounters in a table. The extractor shows all the errors of a sheet.
- **Sdp writes the errors of a failed load as one `Error` log entry to the `ILogger` that you passed to the constructor.** [Logs](#logs) below explains its form. The contents of the errors are already in the log, so do not write them to the log again in `catch`.
- Error messages follow the display language of the environment where the program runs. The examples in this document are in English.

[Validation](../reference/validation.md) gives the full list of error messages.

## Logs

When you load, the following is written to the `ILogger` that you passed to the constructor.

|Level|Message|When|
|-|-|-|
|`Information`|`LoadAsync completed in 12 ms`|Once, after `Current` is replaced|
|`Error`|`LoadAsync failed after 12 ms, errors: 2`|Once, when the load fails, before the exception is thrown. The errors start on the next line, one on each line|
|`Warning`|`LoadAsync canceled after 12 ms`|Once, instead of the `Error` log entry, when all the errors are cancellations (`OperationCanceledException`). The errors are not written|
|`Trace`|`Loaded table 'ItemTable' in 3 ms`|Each time one table is loaded|
|`Trace`|`Built view 'QuestRewardView' in 1 ms`|Each time one view is built. Written only in a project that declares views|

If you load a CSV in which one `Price` of the `Items` sheet is `2000000` and one `Level` of the `Heroes` sheet is `high`, one `Error` log entry is written as follows.

```
LoadAsync failed after 12 ms, errors: 2
Sheet 'Items' of workbook 'GameItems' (record ItemRecord, CSV row 3): Value '2000000' in column 'Price' must be between '0' and '1000000'.
Sheet 'Heroes' of workbook 'GameItems' (record HeroRecord, CSV row 3): Value 'high' in column 'Level' cannot be read as int.
```

- Each error line is the same as the `Message` of the exception. For an `AggregateException` there is one line for each entry in `InnerExceptions`, and an exception thrown in an overridden `Validate` also leaves its message as one line.
- Even if there are several errors, the logger is called only once.
- If the read delegate is canceled and all the errors are `OperationCanceledException`, Sdp does not write the `Error` log entry. It writes only the one line `LoadAsync canceled after 12 ms` as a `Warning`. If a cancellation and other errors occur together, all of them are written in the `Error` log entry.

To see the time that each table takes, lower the minimum log level to `Trace`. The names in the messages are the parameter names of the TableSet and the ViewSet.

## What to read next

- [Validating references between tables](./02-foreign-keys.md) explains the check of columns that point to values in another table.
- [Defining views](./04-views.md) explains how to prepare data structures for lookup from the loaded tables.
- [Using Sdp in Unity](./06-unity.md) explains an example of a load in an environment where files cannot be read by file path.
- [Registering with a DI container](./07-dependency-injection.md) explains how to register tables in a DI container and use them.
- [`StaticDataManager`](../reference/classes/StaticDataManager.md) explains the members of `StaticDataManager`.
- [Diagnostic codes](../reference/diagnostics.md) explains the `SDPxxxx` errors that occur when you build.

---

[Contents](../README.md)

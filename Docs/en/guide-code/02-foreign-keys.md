# Validating references between tables

When a column of one sheet points to a value in another sheet, you can declare a check that the value really exists. This document explains how. One example is a check that the reward item ID of a quest is in the item sheet.

## Why you must declare it

The extractor reads sheets one at a time, so it does not know the values of other sheets. Extraction therefore succeeds even for a quest sheet that contains an item ID that does not exist. If you declare nothing, this mistake shows up only when the program fails to find an item by that ID.

If you add `[ForeignKey]` or `[SwitchForeignKey]` to the column that holds the reference, Sdp checks the reference of every row when it loads the data. If even one reference is wrong, the load fails and Sdp tells you which value of which sheet is wrong.

|Attribute|When to use it|
|-|-|
|`[ForeignKey]`|The column always points to the same table|
|`[SwitchForeignKey]`|The table that the column points to depends on the value of another column in the same record|

## Declaring `[ForeignKey]`

Declare `QuestRecord.RewardItemId` from [Getting started](../01-getting-started.md) so that it points to the `Id` of an item.

```csharp
[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    string Title,
    [ForeignKey("ItemTable", "Id")] int RewardItemId);
```

|Argument|Meaning|
|-|-|
|First, `"ItemTable"`|The table to point to. Write **the TableSet parameter name**. It is not the type name of the table|
|Second, `"Id"`|The name of the parameter to point to in the record of that table|

```csharp
public sealed partial record TableSet(
    ItemTable ItemTable,
    HeroTable HeroTable,
    QuestTable QuestTable);
```

If you declared the TableSet parameter as `ItemTable Items`, write `[ForeignKey("Items", "Id")]`.

There are conditions on the target that a column can point to.

- The table that it points to must be in the same TableSet.
- The column that it points to must be single-value. It cannot point to a collection column.
- The two columns must have the same type. An `int` column points to an `int` column. If the key of a table is a strongly typed wrapper such as `ItemId(int Value)`, a column of the type that the wrapper holds can also point to that table. In that case, point to it with an `int` column. A column of a different type can also point to a table whose key is an enum. [Pointing to a table whose key is an enum](#pointing-to-a-table-whose-key-is-an-enum) explains this case.
- An `int` column with `[ForeignKey]` cannot point to a column that can have no value (`int?`). In the other direction, an `int?` column can point to both an `int` column and an `int?` column.
- The column that it points to does not need `[Key]`. It can also point to a column that is not the key, such as a name column. The foreign key check does not need an index. To find records quickly by that column in your program, put an [index](./01-record-and-table.md#finding-by-a-column-that-is-not-the-key) in that table.
- It can also point to a column of the same table. A prerequisite quest is one example.
- Add only one `[ForeignKey]` to a parameter.
- Sdp checks only the records of tables that are in the TableSet. For the records of a table that is not in the TableSet, a wrong declaration causes no error.

## When Sdp checks and what happens on failure

The check is done in two parts.

|When|What is checked|Result of a failure|
|-|-|-|
|When you build the project|Whether the declaration is correct. The names and types of the table and the column|The build fails with an error that starts with `SDP`|
|When `LoadAsync` loads|Whether the value written in the sheet is in the table that it points to|Throws `AggregateException`, and `Current` does not change|

If one row of the `Quests` sheet contains `9`, which is not in the item sheet, `LoadAsync` throws `AggregateException`. The message of the exception starts with `FK validation failed.` and each wrong value has its own entry in `InnerExceptions`.

```
Sheet 'Quests' of workbook 'GameItems': Value '9' of 'QuestRecord.RewardItemId' not found in 'ItemTable.Id'.
```

- The message starts with the names of the sheet and the workbook that you must fix.
- If the record has a parameter with `[Key]`, the message also shows the key value of that row, as in `'QuestRecord[Id=2].RewardItemId'`.
- If several values are wrong, `InnerExceptions` gets one entry for each value.
- Error messages follow the display language of the environment where the program runs. The examples in this document are in English.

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

`messages` holds the messages to show on the screen or in an editor window. Sdp already writes the contents of the errors to the log, so do not write them to the log again in `catch`. [Logs](./03-load.md#logs) explains the form of the log.

The extractor does not do this check. To catch wrong values before you submit the data, you must load the extracted CSV once. [Setting up a build pipeline](./05-build-pipeline.md) explains how to do this automatically.

## Columns that can have no value

```csharp
[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    string Title,
    [ForeignKey("ItemTable", "Id")] int RewardItemId,
    [NullString("-")][ForeignKey("QuestTable", "Id")] int? PrevQuestId);
```

Sdp does not check rows that have no value. It checks only rows that have a value. `PrevQuestId` is `int?`, but the `Id` column that it points to can be `int`.

## Collection columns

```csharp
[StaticDataRecord("GameItems", "Heroes")]
public sealed partial record HeroRecord(
    int Id,
    string Name,
    [SingleColumnCollection(",")][ForeignKey("ItemTable", "Id")] ImmutableArray<int> StartItemIds);
```

Sdp checks each element. This is the same for a collection written together in one cell and for a collection divided across several cells.

The message shows a wrong element with its number. If the `StartItemIds` cell contains `2,7` and the item sheet has no `7`, the message is as follows. The numbers start from 0.

```
Sheet 'Heroes' of workbook 'GameItems': Value '7' of 'HeroRecord.StartItemIds[1]' not found in 'ItemTable.Id'.
```

You can also use it on a collection whose elements can have no value (`ImmutableArray<int?>`). Sdp skips the elements that have no value and checks only the elements that have a value.

## Parameters of a nested record

`[ForeignKey]` can also be used on a parameter of a nested record. This example declares the items that a monster drops as a collection of nested records.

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

The headers of the `Monsters` sheet continue as `Drops[0].ItemId`, `Drops[0].Rate`, `Drops[1].ItemId`, and so on, and Sdp checks each `ItemId` cell. The message for a wrong value shows the same path as the header. If the `Drops[2].ItemId` cell contains `9`, which is not in the item sheet, the message is as follows.

```
Sheet 'Monsters' of workbook 'GameItems': Value '9' of 'MonsterRecord[Id=1].Drops[2].ItemId' not found in 'ItemTable.Id'.
```

## When the table to point to depends on a value

Use `[SwitchForeignKey]` to declare a column that points to the item sheet when the kind of reward is an item and to the currency sheet when it is a currency. Add one line for each kind.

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

|Argument|Meaning|
|-|-|
|First, `nameof(Kind)`|The condition column. The name of a parameter in the same record|
|Second, `"Item"`|This line applies when the condition column has this value. Write it as a string, and Sdp reads it according to the type of the condition column. For an enum it is the member name, for a number it is the number, and for `bool` it is `"true"` or `"false"`|
|Third, `"ItemTable"`|The table to point to in that case. The TableSet parameter name|
|Fourth, `"Id"`|The name of the parameter to point to in the record of that table|

If the `Rewards` sheet is as follows, the check passes up to row 4 and fails at row 5. The reason is that the currency sheet has no `9`.

|       | **A** | **B**    | **C**    | **D**  |
|-------|-------|----------|----------|--------|
| **1** | Id    | Kind     | TargetId | Amount |
| **2** | 1     | Item     | 1        | 10     |
| **3** | 2     | Currency | 1        | 500    |
| **4** | 3     | Item     | 2        | 1      |
| **5** | 4     | Currency | 9        | 100    |

```
Sheet 'Rewards' of workbook 'GameItems': Value '9' of 'RewardRecord[Id=4].TargetId' not found in 'CurrencyTable.Id' (when column 'Kind' is 'Currency').
```

A row also fails if the value of its condition column matches none of the lines. If you add `Exp` to `RewardKind` and leave the `[SwitchForeignKey]` lines as they are, a row whose `Kind` is `Exp` gives the following message.

```
Sheet 'Rewards' of workbook 'GameItems': 'RewardRecord[Id=5].TargetId': no [SwitchForeignKey] condition matches value 'Exp' in column 'Kind'.
```

- All the `[SwitchForeignKey]` attributes on one parameter must use the same condition column.
- You cannot write the same condition value twice.
- `[ForeignKey]` and `[SwitchForeignKey]` cannot be used together on one parameter.
- An `int` column with `[SwitchForeignKey]` can also point to a column that can have no value (`int?`). Rows where the column that it points to is empty are left out of the search.

## Pointing to a table whose key is an enum

A column of the same enum type can point to a table whose key is declared as an enum. A numeric column or a `string` column can also point to it. The cell of a foreign key column is read by the same rules as the cell of the column that it points to. A key column accepts member names and numbers, so a column that points to the key also accepts both.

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

|Type of the column|Value written in the cell|How Sdp finds it|
|-|-|-|
|`SkillId`|`Heal` or `1002`|Reads the cell by the same rules as an enum key cell and finds the same enum value. You can also write a number that is not declared as a member, such as `1003`|
|`int`|`1002`|Finds the enum value that has the same number. The type of the column must be the same as the underlying type of the enum. If you declared `enum SkillId : byte`, point to it with a `byte` column|
|`string`|`Heal` or `1002`|Reads the cell by the same rules as an enum key cell and finds that enum value. The member name must match exactly, including case. A `string` column accepts any text at extraction, and Sdp checks at load whether the value is correct|

If the `SkillName` cell of the `SkillBooks` sheet contains `Meteor`, which is not in the skill sheet, the message is as follows.

```
Sheet 'SkillBooks' of workbook 'GameItems': Value 'Meteor' of 'SkillBookRecord.SkillName' not found in 'SkillTable.Id'.
```

- With `[SwitchForeignKey]`, the type of the key that each line points to can differ. One `int TargetId` column can point to both an item table whose key is `int` and a skill table whose key is an enum.
- The same is true for a table whose key is a strongly typed wrapper that holds an enum, such as `SkillKey(SkillId Value)`. A `SkillKey` column, a `SkillId` column, a numeric column, or a `string` column can point to it, and the values written in the cells are the same as in the table above.
- For an enum that is used as a key, write a value for every member, as in `Fireball = 1001`. Without written values, the numbers change when you add a member or change the order of the members. Then a number written in the sheet points to a different member. If a member has no value, the build fails with error `SDP0037`.

### Pointing to an enum column that is not the key

A column can also point to an enum column that is not the key, such as `Skill` in a record declared as `[Key] int Id, SkillId Skill`. The cells of this column contain only member names, so write member names in the column that points to it too. Write the number of a member only in a numeric column.

|Type of the column|Value written in the cell|Reason|
|-|-|-|
|`SkillId`|`Heal`|Accepts only a member name, because the cell is read by the same rules as the cell of the column that it points to|
|`int`|`1002`|A numeric column cannot contain a name, so write the number of the member. The member that has that number must be in the column that the numeric column points to|
|`string`|`Heal`|Accepts only a member name, because the cell is read by the same rules as the cell of the column that it points to. Does not accept `1002`|

- For an enum that a numeric column points to, write a value for every member, as in `Fireball = 1001`. If a member has no value, the build fails with error `SDP0233`. A `SkillId` column and a `string` column point by name, so they can also point to an enum that has no written values.
- A `string` column accepts numbers only when the column that it points to has `[Key]`. It accepts only member names even when that column is a foreign key column that points to a key and therefore contains a number such as `1003`. To point by number, point directly to the table that has the key.
- If another record uses `SkillId` as `[Key]`, a foreign key column of type `SkillId` also accepts numbers at extraction. This is because the extractor does not know which column a foreign key points to. At load, Sdp checks whether the member that has that number is in the column that the foreign key points to.

## What to read next

- [`[ForeignKey]`](../reference/attributes/ForeignKey.md) and [`[SwitchForeignKey]`](../reference/attributes/SwitchForeignKey.md) explain all the arguments of the two attributes and the format for writing condition values.
- [Diagnostic codes](../reference/diagnostics.md) explains the meaning of the `SDP` errors that occur when you build the project and how to fix them.
- [Load and lookup](./03-load.md) explains `LoadAsync` and `Current`.
- [Checking data by extracting it](../guide-data/02-extract.md) is the document that data authors read when they run into this error.

---

[Contents](../README.md)

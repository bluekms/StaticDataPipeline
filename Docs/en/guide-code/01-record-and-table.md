<!-- source: Docs/ko/guide-code/01-record-and-table.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Adding records and tables

To use one sheet in your program, declare one record and one table. This document continues the `GameItems` example from [Getting started](../01-getting-started.md). It explains how to write the declarations and how to find rows in a table.

|Declaration|What it does|
|-|-|
|Record|Defines the columns that make up one row of the sheet. It also states the conditions that the column values must meet|
|Table|Holds all the loaded records and gives you ways to find rows. You can add your own indexes and validation|
|TableSet|The list of tables that `StaticDataManager` loads|

## Declaring a record

Declare a record as a `sealed partial record` with `[StaticDataRecord]`. One parameter is one column of the sheet.

```csharp
using Sdp.Attributes;

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    int Price);
```

- The first argument is the workbook name without the extension, and the second argument is the sheet name. The extracted CSV is named `GameItems.Items.csv`.
- The parameter name is the header name in the sheet. The two must match exactly, including case.
- The sheet can have more columns that are not in the record. The extractor extracts only the columns that are in the record.
- You must add `partial`. The source generator adds the code that reads the CSV to this record.
- You must also add `sealed`. A record without `sealed` makes a virtual call each time it compares two values.

### When the start cell differs between sheets

You set the start cell of the header with `--start-cell` when you run the extractor. If only a certain sheet starts at a different cell, write the cell address as the third argument of that record.

```csharp
[StaticDataRecord("GameItems", "Heroes", "B3")]
public sealed partial record HeroRecord(
    [Key] int Id,
    string Name,
    int Level);
```

A record with a third argument is read from that cell, whatever `--start-cell` says.

## Adding conditions to columns

The type and the attributes of a parameter define the conditions that the column values must meet. The conditions are checked both when the CSV is extracted and when the data is loaded.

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

The `Items` sheet that this record reads is as follows. It is the sheet from [Getting started](../01-getting-started.md) with the `Name` header changed to `ItemName` and the `Description` and `Memo` columns added.

|       | **A** | **B**    | **C** | **D**      | **E**       | **F**         |
|-------|-------|----------|-------|------------|-------------|---------------|
| **1** | Id    | ItemName | Price | Category   | Description | Memo          |
| **2** | 1     | Potion   | 100   | Consumable | Heals 50 HP | Early reward  |
| **3** | 2     | Sword    | 5000  | Weapon     | -           |               |
| **4** | 3     | Shield   | 4000  | Armor      | -           | Check balance |

`Memo` is a column that is not in the record. It can stay in the sheet, and the extractor does not extract it.

|Declaration|Meaning|
|-|-|
|`[ColumnName("ItemName")]`|Use it when the header name in the sheet differs from the parameter name. The header of this column is `ItemName`|
|`[Range(0, 1_000_000)]`|The value must be between 0 and 1,000,000|
|`ItemCategory Category`|For an enum type, write the member name in the cell. The name is case-sensitive|
|`[NullString("-")] string?`|A column that can have no value. If the cell contains `-`, Sdp reads it as `null`|

- For a column that can have no value, declare the type as nullable and always add `[NullString]` with it. If you leave it out, the build fails with an error.
- `[NullString]` cannot be used on a column that is not nullable.
- Decide with the data authors what to use as the marker for no value. Make it match what [Writing sheets](../guide-data/01-sheet.md) tells the data authors.

The other attributes are explained one by one in the [Reference section of the contents](../README.md#5-reference). [Collections](../reference/types/collections.md) and [Nested records](../reference/types/nested-records.md) explain how to put several values in one column and how to put a record inside a record. For a record with a complex schema, make the header as described in [Generating and using standard headers](../guide-common/standard-header.md).

## Declaring a table

Declare a table as a `partial class` derived from `StaticDataTable<Record>`. If you add no features, one line is enough.

```csharp
using Sdp.Table;

public partial class ItemTable : StaticDataTable<ItemRecord>;

public partial class HeroTable : StaticDataTable<HeroRecord>;
```

A declared table is loaded only if you write it as a parameter of the TableSet.

```csharp
public partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable);
}
```

- Read all the records of the sheet from the `Records` of the table. `Records` is an `ImmutableArray<ItemRecord>` and keeps the row order of the CSV.
- A table derives directly from `StaticDataTable<Record>`. If it derives through another class, the build fails with an error.
- If you do not declare a constructor, the source generator makes one. If you declare one yourself, declare a constructor that takes one `ImmutableArray<Record>`.
- Declare the records, the tables, and the TableSet in the same project.

[Load and lookup](./03-load.md) explains how to load.

## Finding by key

If you add `[Key]` to one parameter of the record, the source generator makes `Get` and `TryGet` on the table. You do not need to write anything in the table.

```csharp
var tables = staticData.Current;

var sword = tables.ItemTable.Get(2);

if (tables.ItemTable.TryGet(99, out var item))
{
    Console.WriteLine(item.Name);
}
```

|Method|When the key does not exist|
|-|-|
|`Get(key)`|Throws `KeyNotFoundException`|
|`TryGet(key, out record)`|Returns `false`|

The message of the exception that `Get` throws is as follows.

```
Key '99' not found in 'ItemRecord'.
```

- `[Key]` can be used on only one parameter of each record, and it cannot be used on a nullable parameter.
- A column with `[Key]` must have a different value in every row. If the same value appears twice, extraction fails and the load fails.
- The source generator does not make `Get` and `TryGet` on the table of a record without `[Key]`.
- It also does not make them if you declared a `Get` or `TryGet` that takes the key type on the table yourself.

### Not making a key index

Add `[NoKeyIndex]` to a table that has a key but never needs a lookup by key. Sdp does not make `Get` and `TryGet`, which saves the memory and the load time of one index.

```csharp
[NoKeyIndex]
public partial class HeroTable : StaticDataTable<HeroRecord>;
```

With `[NoKeyIndex]`, Sdp still checks the key values for duplicates.

## Finding by a column that is not the key

To find rows by a column that is not the key, put an index in the table yourself. There are two kinds of index.

|Index|When to use it|Result of `Get`|
|-|-|-|
|`UniqueIndex<Key, Record>`|A column whose value is different in every row|One record. If there is none, `KeyNotFoundException`|
|`MultiIndex<Key, Record>`|A column where several rows have the same value|A list of records. If there is none, an empty list|

This table finds one item by name and several items by category.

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

- Make the indexes in the constructor. The constructor takes one `ImmutableArray<ItemRecord>` and passes it to `base`.
- You can still use the `Get` and `TryGet` that `[Key]` makes in a table that has its own indexes.
- `UniqueIndex` also has `TryGet`. For a lookup where the value might not exist, expose `TryGet`.
- `UniqueIndex` checks the values for duplicates when you make it. If two items have the same name, it throws `InvalidOperationException` and the load fails. `LoadAsync` puts this exception in the `InnerExceptions` of an `AggregateException` and throws it.

```
Duplicate key 'Sword' in 'ItemRecord'.
```

## Additional validation in a table

Check the value of one column with an attribute such as `[Range]`. An attribute cannot express a rule that must look at several rows together, so override `Validate` of the table to check such a rule. If the data breaks the rule, throw an exception.

This example checks that every category has at least one item.

```csharp
public partial class ItemTable : StaticDataTable<ItemRecord>
{
    protected override void Validate()
    {
        foreach (var category in Enum.GetValues<ItemCategory>())
        {
            if (!Records.Any(x => x.Category == category))
            {
                throw new InvalidOperationException($"No items in the '{category}' category.");
            }
        }
    }
}
```

- Sdp calls `Validate` immediately after it makes the table. If it throws an exception, the load fails. The exception is in the `InnerExceptions` of the `AggregateException` that `LoadAsync` throws.
- `Validate` runs only at load. The extractor does not do this check. If one column is enough to check a rule, declare the rule with an attribute. Then the data authors can check it early when they extract.
- For a column that points to a value in another table, use `[ForeignKey]` for the check, not `Validate`. [Validating references between tables](./02-foreign-keys.md) explains how.

## What to read next

- [Validating references between tables](./02-foreign-keys.md) explains columns that point to values in another sheet.
- [Load and lookup](./03-load.md) explains how to load and reload the tables that you declared.
- [Defining views](./04-views.md) explains how to combine several tables for lookup.
- [`StaticDataTable`](../reference/classes/StaticDataTable.md), [`UniqueIndex`](../reference/classes/UniqueIndex.md), and [`MultiIndex`](../reference/classes/MultiIndex.md) explain all the members of tables and indexes.
- [Validation](../reference/validation.md) gives the full list of the checks done at extraction and at load.
- [Diagnostic codes](../reference/diagnostics.md) explains the meaning of the `SDP` errors that occur when you build the project and how to fix them.

---

[Contents](../README.md)

# StaticDataPipeline (Sdp)

**StaticDataPipeline (Sdp)** is a library that validates Excel data against C# record declarations, loads it into immutable data structures, and looks it up in memory at high speed.

Documentation: [English](./Docs/en/README.md), [中文 (简体)](./Docs/zh-Hans/README.md), [中文 (繁體)](./Docs/zh-Hant/README.md), [日本語](./Docs/ja/README.md), [한국어](./Docs/ko/README.md). The Korean documentation is the source of truth. The other languages were translated from it by AI and may contain unnatural wording. Thank you for your understanding.

- **[Data authors and code authors do not wait for each other.](./Docs/en/02-introduction.md#data-authors-and-code-authors-do-not-wait-for-each-other)** After they agree on the file, sheet, and column names, the data author edits only the workbook and the code author edits only the C# declarations.
- **[Sdp reports errors at the earliest point.](./Docs/en/02-introduction.md#sdp-reports-errors-at-the-earliest-point)** It checks when you build the project, when you extract the CSV, and when you load the data.
- **[You manage the data specification as record declarations.](./Docs/en/02-introduction.md#you-manage-the-data-specification-as-record-declarations)** You express types, columns, and foreign key relations with C# records and attributes, and the source generator generates the code that loads and validates.
- **[Loaded data does not change.](./Docs/en/02-introduction.md#loaded-data-does-not-change)** Records and collections are all immutable.
- **[Sdp also works in Unity.](./Docs/en/02-introduction.md#what-changed-in-20)** It loads without reflection, so you can use it as is in IL2CPP builds.

Sdp suits data that is loaded once and then only read, as in game servers and clients and simulation tools.

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    [Range(0, 1_000_000)] int Price);

public partial class ItemTable : StaticDataTable<ItemRecord>;
```

```csharp
await staticData.LoadAsync("./csv");

var sword = staticData.Current.ItemTable.Get(2);
Console.WriteLine($"{sword.Name}: {sword.Price}");
```

The code that reads the CSV and the `Get` method, which is not in the declaration, are generated when you build the project. The full example, including how to declare `staticData`, is in [Getting started](./Docs/en/01-getting-started.md).

If you are new to Sdp, start by following **[Getting started](./Docs/en/01-getting-started.md)**. It covers everything from installation to lookup on one page. [Introduction](./Docs/en/02-introduction.md) explains how Sdp raises productivity and at which stages it works.

People do only two things by hand: write the workbooks and write the C# declarations. A build pipeline can run the rest automatically. [Introduction](./Docs/en/02-introduction.md#how-sdp-works) has a diagram that shows this flow on one page.

## Contents

### 1. [Getting started](./Docs/en/01-getting-started.md)

You can follow installation, declaration, extraction, load, and lookup with a simple example.

### 2. [Introduction](./Docs/en/02-introduction.md)

Key benefits, what changed in 2.0, and how Sdp works.

### 3. Guide for data authors

- [Writing sheets](./Docs/en/guide-data/01-sheet.md)
- [Checking data by extracting it](./Docs/en/guide-data/02-extract.md)
- [Generating and using standard headers](./Docs/en/guide-common/standard-header.md)

### 4. Guide for code authors

After you agree on the data structure, data authors and code authors can work at the same time without waiting for each other.

- [Adding records and tables](./Docs/en/guide-code/01-record-and-table.md)
- [Validating references between tables](./Docs/en/guide-code/02-foreign-keys.md)
- [Load and lookup](./Docs/en/guide-code/03-load.md)
- [Defining views](./Docs/en/guide-code/04-views.md)
- [Setting up a build pipeline](./Docs/en/guide-code/05-build-pipeline.md)
- [Using Sdp in Unity](./Docs/en/guide-code/06-unity.md)
- [Registering with a DI container](./Docs/en/guide-code/07-dependency-injection.md)

Read together with: [Generating and using standard headers](./Docs/en/guide-common/standard-header.md)

### 5. Reference

You can check usage with short examples.

- **Attributes**: [`[ColumnName]`](./Docs/en/reference/attributes/ColumnName.md), [`[DateTimeFormat]`](./Docs/en/reference/attributes/DateTimeFormat.md), [`[ForeignKey]`](./Docs/en/reference/attributes/ForeignKey.md), [`[Ignore]`](./Docs/en/reference/attributes/Ignore.md), [`[Interval]`](./Docs/en/reference/attributes/Interval.md), [`[Key]`](./Docs/en/reference/attributes/Key.md), [`[Length]`](./Docs/en/reference/attributes/Length.md), [`[NoKeyIndex]`](./Docs/en/reference/attributes/NoKeyIndex.md), [`[NullString]`](./Docs/en/reference/attributes/NullString.md), [`[Range]`](./Docs/en/reference/attributes/Range.md), [`[RegularExpression]`](./Docs/en/reference/attributes/RegularExpression.md), [`[SingleColumnCollection]`](./Docs/en/reference/attributes/SingleColumnCollection.md), [`[StaticDataRecord]`](./Docs/en/reference/attributes/StaticDataRecord.md), [`[SwitchForeignKey]`](./Docs/en/reference/attributes/SwitchForeignKey.md), [`[TimeSpanFormat]`](./Docs/en/reference/attributes/TimeSpanFormat.md), [Attributes that compare two columns](./Docs/en/reference/attributes/comparison.md)
- **Classes**: [`StaticDataTable`](./Docs/en/reference/classes/StaticDataTable.md), [`UniqueIndex`](./Docs/en/reference/classes/UniqueIndex.md), [`MultiIndex`](./Docs/en/reference/classes/MultiIndex.md), [`StaticDataManager`](./Docs/en/reference/classes/StaticDataManager.md), [`StaticDataView`](./Docs/en/reference/classes/StaticDataView.md)
- **Supported types**: [Single values](./Docs/en/reference/types/single-values.md), [Strongly typed wrappers and enum keys](./Docs/en/reference/types/strongly-typed-wrappers.md), [Collections](./Docs/en/reference/types/collections.md), [Nested records](./Docs/en/reference/types/nested-records.md)
- **Tools**: [`ExcelColumnExtractor`](./Docs/en/reference/tools/ExcelColumnExtractor.md), [`StaticDataHeaderGenerator`](./Docs/en/reference/tools/StaticDataHeaderGenerator.md)
- [Installation](./Docs/en/reference/installation.md)
- [Validation](./Docs/en/reference/validation.md)
- [Source generator](./Docs/en/reference/source-generator.md)
- [Diagnostic codes](./Docs/en/reference/diagnostics.md)

### 6. Reading order by role

We recommend that you follow [Getting started](./Docs/en/01-getting-started.md) once to the end and then find and read each document when you need it. If you read in order from the beginning, the following order works well for each role.

- **Data author**
  1. [Introduction](./Docs/en/02-introduction.md)
  2. [Writing sheets](./Docs/en/guide-data/01-sheet.md)
  3. [Checking data by extracting it](./Docs/en/guide-data/02-extract.md)
  4. [Generating and using standard headers](./Docs/en/guide-common/standard-header.md)
- **Code author**
  1. [Introduction](./Docs/en/02-introduction.md)
  2. [Getting started](./Docs/en/01-getting-started.md)
  3. From [Adding records and tables](./Docs/en/guide-code/01-record-and-table.md) to [Defining views](./Docs/en/guide-code/04-views.md)
  4. For a record with a complex schema, [Generating and using standard headers](./Docs/en/guide-common/standard-header.md)
  5. If the project build fails with an `SDPxxxx` error, [Diagnostic codes](./Docs/en/reference/diagnostics.md)
- **Build pipeline owner**
  1. [Setting up a build pipeline](./Docs/en/guide-code/05-build-pipeline.md)
  2. [`ExcelColumnExtractor`](./Docs/en/reference/tools/ExcelColumnExtractor.md), [`StaticDataHeaderGenerator`](./Docs/en/reference/tools/StaticDataHeaderGenerator.md)
  3. [Validation](./Docs/en/reference/validation.md)
  4. For a Unity project, [Using Sdp in Unity](./Docs/en/guide-code/06-unity.md)
- **Runtime integration owner**
  1. [Load and lookup](./Docs/en/guide-code/03-load.md)
  2. [Defining views](./Docs/en/guide-code/04-views.md)
  3. If you use a DI container, [Registering with a DI container](./Docs/en/guide-code/07-dependency-injection.md)
  4. [`StaticDataManager`](./Docs/en/reference/classes/StaticDataManager.md)

### 7. [License](./Docs/en/reference/license.md)

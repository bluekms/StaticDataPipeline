<!-- source: Docs/ko/01-getting-started.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Getting started

Follow this document to load the data of three Excel sheets and look it up at run time in C#. Step 1 explains installation, so you do not need to read another document first.

By the end, you will have made the following.

- A workbook, `GameItems.xlsx`, with three sheets
- A record and a table declared for each sheet
- `GameStaticData`, which loads the three tables at the same time with one `LoadAsync` call
- A program that finds rows by key in the loaded tables and prints them

This document covers only the core of Sdp. The documents in [What to read next](#what-to-read-next) explain features such as foreign keys and views.

## What people do

When you use Sdp, people make only two things by hand: the workbook and the C# declarations. The **data author** fills in the workbook, and the **code author** declares the records in C#. After they agree on the workbook name, the sheet names, and the column names, the data author and the code author can work without waiting for each other.

![The order of using Sdp. The code author installs and declares in steps 1 to 3 and builds the project in step 4. The data author writes the sheets in step 5. In the build pipeline, step 6, CSV extraction, takes the records and the workbook and makes the CSV. At runtime, step 7, load and lookup, takes the CSV and the assembly.](./images/getting-started-flow.svg)

Yellow marks the steps that people do by hand, and blue marks the steps that Sdp handles.

You can do steps 2 to 4 and step 5 at the same time. What the data author and the code author made comes together in step 6, because the extractor reads both the records and the workbook.

## 1. Install

You need the .NET 10 SDK.

Download two files from the [Releases page](https://github.com/bluekms/StaticDataPipeline/releases).

- `Sdp-v<version>.zip`
- `Sdp.Tools-v<version>-win-x64.zip` (on Linux, `Sdp.Tools-v<version>-linux-x64.zip`)

Create a console project.

```bash
dotnet new console -o MyGame
```

Extract `Sdp-v<version>.zip` into the `MyGame/libs` folder. Put the extractor `ExcelColumnExtractor.exe` from the tools zip in the `MyGame` folder. You use the extractor in step 6.

Add the following to `MyGame/MyGame.csproj`.

```xml
<ItemGroup>
  <Reference Include="Sdp">
    <HintPath>libs\net10.0\Sdp.dll</HintPath>
  </Reference>
  <Analyzer Include="libs\analyzers\Sdp.SourceGenerator.dll" />
  <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="9.0.7" />
</ItemGroup>
```

- `Sdp.dll` is the library that defines the attributes, `StaticDataTable`, and `StaticDataManager`.
- `Sdp.SourceGenerator.dll` generates the code that reads CSV when you build the project. It is not a library used at run time, so specify it with `<Analyzer>` to reference it **as an analyzer**.
- `Microsoft.Extensions.Logging.Abstractions` is a package that `Sdp.dll` uses. A direct reference to the dll does not bring this package in, so add it separately.

The folder that you make in this document looks like this.

```
MyGame/
├── MyGame.csproj
├── ExcelColumnExtractor.exe
├── libs/               folder where Sdp-v<version>.zip is extracted
│   ├── net10.0/
│   │   └── Sdp.dll
│   └── analyzers/
│       └── Sdp.SourceGenerator.dll
├── Program.cs          step 7
├── GameStaticData.cs   step 3
├── Records/            step 2
│   └── GameRecords.cs
├── Excels/             step 5
│   └── GameItems.xlsx
└── csv/                created in step 6
```

[Installation](./reference/installation.md) explains the other files on Releases and the language of the messages from the tools. For a Unity project, finish this document and then continue with [Using Sdp in Unity](./guide-code/06-unity.md).

## 2. Declare the records

Create `Records/GameRecords.cs`.

```csharp
using Sdp.Attributes;

public enum ItemCategory
{
    Consumable,
    Weapon,
    Armor,
}

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    [Range(0, 1_000_000)] int Price,
    ItemCategory Category);

[StaticDataRecord("GameItems", "Heroes")]
public sealed partial record HeroRecord(
    int Id,
    string Name,
    int Level);

[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    [RegularExpression(@"^.{1,50}$")] string Title,
    int RewardItemId);
```

- The first argument of **`[StaticDataRecord("file", "sheet")]`** is the workbook name without the extension, and the second argument is the sheet name. `ItemRecord` reads the `Items` sheet of `GameItems.xlsx`, and the extracted CSV is `GameItems.Items.csv`.
- **The parameter names are the header names of the sheet.**
- **`partial`** is required. The source generator adds code to the types that you declare. Declare records, tables, the TableSet, and the type derived from `StaticDataManager` all as `partial`.
- **`sealed`** is required on records. A `sealed` record does not go through a virtual call when values are compared, which helps performance. If you omit it, the project build fails with an error. You do not need it on tables or on the type derived from `StaticDataManager`.
- **`[Key]`** checks that the `Id` value is different in every row. A parameter with `[Key]` becomes the key that finds this record, and the source generator makes `Get` and `TryGet`, which find by key, on the table.
- **`[Range(0, 1_000_000)]`** checks that the `Price` value is between 0 and 1,000,000.
- **`[RegularExpression(@"^.{1,50}$")]`** checks that the `Title` value matches the regular expression. Here, that means 1 to 50 characters.

The checks of the three attributes run both when you extract the CSV in step 6 and when you load in step 7. So the data author can run the extractor on their own PC and check the values before submitting the data.

## 3. Declare the tables and the StaticDataManager

Create `GameStaticData.cs`. A table derives from `StaticDataTable<Record>`, and `GameStaticData` derives from `StaticDataManager<TableSet>`.

```csharp
using Microsoft.Extensions.Logging;
using Sdp.Manager;
using Sdp.Table;

public partial class ItemTable : StaticDataTable<ItemRecord>;

public partial class HeroTable : StaticDataTable<HeroRecord>;

public partial class QuestTable : StaticDataTable<QuestRecord>;

public partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

- Leave the body of each table empty. With this declaration alone, you can read all records of the sheet from the `Records` of the table. `Records` keeps the row order of the CSV.
- `ItemRecord` has `[Key]`, so the source generator makes `Get(int key)` and `TryGet` on `ItemTable`. It does not make them on `HeroTable` and `QuestTable`, which have no `[Key]`. To find by a column that is not a key, define an index on the table yourself. [Adding records and tables](./guide-code/01-record-and-table.md) explains how.
- Write the tables that `GameStaticData` loads as the parameters of the **TableSet** record. When a sheet is added, add one line to the parameter list of the TableSet.
- The records, the tables, the TableSet, and `GameStaticData` must be in the same project.

## 4. Build the project

When you have come this far, build the project.

```bash
dotnet build
```

You can do this step without the workbook or the CSV.

If the build fails with an error that starts with `SDP`, a declaration has a defect. A missing `partial` is the most common case. [Diagnostic codes](./reference/diagnostics.md) explains what each error means and how to fix it.

## 5. Write the sheets

Create `Excels/GameItems.xlsx` with three sheets: `Items`, `Heroes`, and `Quests`. In each sheet, write one header row that starts at `A1` and fill in the data below it. For the headers, use the parameter names from step 2 exactly as written.

`Items` sheet:

|       | **A** | **B**  | **C** | **D**      |
|-------|-------|--------|-------|------------|
| **1** | Id    | Name   | Price | Category   |
| **2** | 1     | Potion | 100   | Consumable |
| **3** | 2     | Sword  | 5000  | Weapon     |
| **4** | 3     | Shield | 4000  | Armor      |

`Heroes` sheet:

|       | **A** | **B**  | **C** |
|-------|-------|--------|-------|
| **1** | Id    | Name   | Level |
| **2** | 1     | Knight | 10    |
| **3** | 2     | Archer | 8     |

`Quests` sheet:

|       | **A** | **B**         | **C**        |
|-------|-------|---------------|--------------|
| **1** | Id    | Title         | RewardItemId |
| **2** | 1     | First Steps   | 1            |
| **3** | 2     | Forge a Sword | 2            |

- In `Category`, write the name of an enum member. The name is case-sensitive.
- You can keep more columns in the sheet that are not in the record, such as a memo. The extractor extracts only the columns that the record needs.
- In this example, the headers are short and the schema of the records is simple, so you can write the headers by hand. For a record with a complex schema, make the headers with the [standard header generator](./guide-common/standard-header.md) and paste them into the sheet.

## 6. Extract the CSV

In the `MyGame` folder, run the extractor that you downloaded in step 1.

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv
```

|Argument|Meaning|
|-|-|
|`--record-path`|Folder that contains the record `.cs` files|
|`--excel-path`|Folder that contains the workbooks|
|`--output-path`|Folder to write the CSV to|

On Linux, change only the executable name to `ExcelColumnExtractor`.

The extractor makes one CSV for each sheet in the `csv` folder. The file names have the form `{file}.{sheet}.csv`.

```
csv/
├── GameItems.Items.csv
├── GameItems.Heroes.csv
└── GameItems.Quests.csv
```

`GameItems.Items.csv`:

```
Id,Name,Price,Category
1,Potion,100,Consumable
2,Sword,5000,Weapon
3,Shield,4000,Armor
```

While it makes the CSV, the extractor also runs checks. It checks that the sheet has the headers that the record requires, that the cell values fit their types, that the values obey `[Range]` and `[RegularExpression]`, and that the enum names are correct. If any of these is wrong, it logs which column of which sheet is wrong and then returns a nonzero exit code.

Change one `Price` in the `Items` sheet to `2000000` and run the extractor again. The value is outside `[Range(0, 1_000_000)]`, so extraction fails. After you see the failure, restore the value.

## 7. Load and look up

Replace `Program.cs` with the following.

```csharp
using Microsoft.Extensions.Logging.Abstractions;

var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
await staticData.LoadAsync("./csv");

var tables = staticData.Current;

var sword = tables.ItemTable.Get(2);
Console.WriteLine($"{sword.Name}: {sword.Price}");

foreach (var quest in tables.QuestTable.Records)
{
    Console.WriteLine($"{quest.Id} {quest.Title}");
}
```

```bash
dotnet run
```

```
Sword: 5000
1 First Steps
2 Forge a Sword
```

- When you pass the path of the CSV folder to `LoadAsync`, it loads and validates all tables of the TableSet.
- When you call `LoadAsync` again, it loads new data. Until the load and the validation finish, you can keep looking up the existing tables. When they finish, it atomically replaces `Current` with the new data.
- You must access tables only through `Current`. If you keep a table somewhere else and use it, old data and new data can mix after `LoadAsync` is called again. [Load and lookup](./guide-code/03-load.md) explains the details.
- At run time, you need only the built assembly and the `csv` folder. You do not need the workbook or the extractor.

When a sheet is added, add one record, one table, and one TableSet parameter, and repeat steps 2 through 7.

## What to read next

|Topic|Document|
|-|-|
|How to write sheets|[Writing sheets](./guide-data/01-sheet.md)|
|How to check data before you submit it|[Checking data by extracting it](./guide-data/02-extract.md)|
|How to write headers for records with a complex schema|[Generating and using standard headers](./guide-common/standard-header.md)|
|How to look up by a column that is not a key|[Adding records and tables](./guide-code/01-record-and-table.md)|
|Validation of columns that reference values in another sheet|[Validating references between tables](./guide-code/02-foreign-keys.md)|
|How to reload data on a server|[Load and lookup](./guide-code/03-load.md)|
|How to run extraction in CI|[Setting up a build pipeline](./guide-code/05-build-pipeline.md)|
|How to use Sdp in Unity|[Using Sdp in Unity](./guide-code/06-unity.md)|
|The benefits of Sdp and how it works|[Introduction](./02-introduction.md)|

---

[Contents](./README.md)

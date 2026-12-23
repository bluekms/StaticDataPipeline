<!-- source: Docs/ko/02-introduction.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Introduction

**StaticDataPipeline (Sdp)** is a library that validates static data written in Excel against C# record declarations, loads it into immutable data structures, and looks it up in memory at high speed. It suits data that is loaded once and then only read, as in game servers and clients and simulation tools.

If you are new to Sdp, follow [Getting started](./01-getting-started.md) first. This document explains the benefits of Sdp and the stages at which Sdp works.

## Key benefits

#### Data authors and code authors do not wait for each other

After they agree on the workbook name, the sheet names, and the column names, the data author and the code author can work at the same time. Small changes come up often during the work. With Sdp, you do not need to wait for the other person to finish in order to match each of those changes. The data author edits only the workbook, and the code author edits only the C# declarations. If the workbook and the C# declarations do not match, the extractor tells you which column of which sheet does not match.

#### Sdp reports errors at the earliest point

You learn about errors earlier than when you run the program to check, so you spend less time on fixes.

- **When you build the project**, the source generator reports defects in the declarations as `SDPxxxx` errors.
- **When you extract the CSV**, the extractor checks the cell values. If you run extraction in CI, you learn about bad data before it is merged, and the data author can also run the extractor first on their own PC.
- **When you load the data**, `LoadAsync` checks the cell values again, checks the foreign key values, and then builds the views.

#### You manage the data specification as record declarations

You express types, columns, and foreign key relations with C# records and attributes. These declarations alone are enough to load the data and validate it. The source generator automatically generates the code that loads and validates when you build the project.

#### The same declarations always generate the same code

If you ask an AI to write the code that loads data, the same request can produce different code each time. In Sdp, the source generator reads the declarations and generates the code, so the same declarations always produce the same code. In a review, you only need to check the declarations.

#### Loaded data does not change

Records are immutable, and collections are also immutable types such as `ImmutableArray`, `FrozenSet`, and `FrozenDictionary`. After the load, you cannot change the data by mistake. [`FrozenSet`](https://learn.microsoft.com/en-us/dotnet/api/system.collections.frozen.frozenset-1) and [`FrozenDictionary`](https://learn.microsoft.com/en-us/dotnet/api/system.collections.frozen.frozendictionary-2) are data structures specialized for fast lookup.

## What changed in 2.0

1.x read records through reflection at run time. From 2.0, the code that the source generator generates when you build the project does all of the CSV mapping, table loading, foreign key validation, and view building.

- The load is faster because it does not examine types through reflection at run time.
- It works as is in AOT environments such as IL2CPP and with code stripping.
- You learn about defects in the declarations when you build the project, not when you run it.
- You can also use it in older Unity versions that cannot run the Sdp source generator, such as Unity 2021 LTS. [Using Sdp in Unity](./guide-code/06-unity.md) explains how.

## How Sdp works

People do only two things by hand: write the workbooks and write the C# declarations. A build pipeline can run the rest automatically.

![How Sdp works. The workbook of the data author and the C# declarations of the code author go into the extractor in the build pipeline, and the C# declarations also go into the project build. At runtime, LoadAsync takes the CSV that the extractor made and the assembly that the project build made, and after that the application looks up data through Current.](./images/sdp-flow.svg)

Yellow marks what people make by hand, and blue marks what Sdp does.

- The **data author** fills in the data in the workbook.
- The **code author** declares the records, the tables, and the `StaticDataManager` in C#.
- The **build pipeline** extracts the workbook to CSV with the extractor (`ExcelColumnExtractor`) and builds the project to make the assembly. When the project is built, the source generator (`Sdp.SourceGenerator`) generates the code that loads the data.
- At **runtime**, `LoadAsync` loads the CSV, and the application looks up the current snapshot of the tables through `Current`.

## Getting started with Sdp

Follow [Getting started](./01-getting-started.md), a single page, to the end. It covers only the core, from installation to lookup, so it does not take long. The guide documents then cover features such as foreign keys and views.

---

[Contents](./README.md)

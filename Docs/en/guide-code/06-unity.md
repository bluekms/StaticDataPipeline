<!-- source: Docs/ko/guide-code/06-unity.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Using Sdp in Unity

This document explains how to add Sdp to a Unity project and load CSV files. You declare records, tables, and `GameStaticData` the same way as on a server, so we recommend that you finish [Getting started](../01-getting-started.md) first.

Sdp reads CSV files with code that the source generator generates when you build the project. It does not inspect types with reflection at run time, so it works as is in IL2CPP builds and with code stripping. You do not need `link.xml`.

Loading and lookup were confirmed to work on the following Unity versions.

|Unity|Confirmed configuration|
|-|-|
|Unity 2021.3|IL2CPP build with Managed Stripping Level High|
|Unity 6.3|Editor and Mono build|

## Steps to follow

Steps 1 and 2 are in separate documents for each Unity version. Follow the document for your version, and then come back to step 3 of this document.

![Steps to follow for each Unity version. For Unity 6.0 or later, add Sdp.dll and the dependency DLLs, and then add the source generator as an analyzer. For versions before Unity 6.0, add Sdp.dll and the dependency DLLs, and then generate code outside Unity. After that, declaring for C# 9 and loading CSV are the same.](./images/unity-setup-flow.svg)

|Unity|Document that explains steps 1 and 2|
|-|-|
|Unity 6.0 or later|[Adding Sdp to Unity 6.0 or later](./06a-unity-setup-6.md)|
|Before Unity 6.0|[Adding Sdp to Unity versions before 6.0](./06b-unity-setup-before-6.md)|

The source generator of Sdp runs on compilers with Roslyn 4.3 or later. In Unity, Unity 6.0 (version number 6000.0) is the first version that uses Roslyn 4.3, so step 2 differs by version. You can select a version and check this in [Create and use a source generator](https://docs.unity3d.com/Manual/create-source-generator.html) in the Unity manual.

## 3. Declaring for C# 9

The compilers of Unity 2021.3 and Unity 6.3 support up to C# 9, and the runtime is .NET Standard 2.1. No matter how you add the source generator, replace newer syntax and types as follows.

|What you cannot use|In Unity|
|-|-|
|Primary constructor of a class `class GameStaticData(ILogger logger)`|Do not write a constructor. To pass a logger, write a regular constructor as in [Viewing logs](#viewing-logs)|
|Class without a body `class ItemTable : StaticDataTable<ItemRecord>;`|A class with empty braces|
|File-scoped namespace `namespace MyGame;`|A namespace with braces|
|`nameof(Kind)` that points to a parameter of the same record inside an attribute on a parameter|The string `"Kind"`. This limitation was confirmed in Unity 2021.3|
|`DateOnly`, `TimeOnly`|`DateTime`. The first two types are not in .NET Standard 2.1|

```csharp
public partial class ItemTable : StaticDataTable<ItemRecord>
{
}

public partial class GameStaticData : StaticDataManager<GameStaticData.TableSet>
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

To compile a record, the compiler needs the `IsExternalInit` type, but Unity 2021.3 and Unity 6.3 do not have it. Add one file with the following content to the Unity project.

```csharp
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit
    {
    }
}
```

## 4. Loading CSV

Put the extracted CSV files under `Assets/StreamingAssets`. There are two ways to read them, depending on the platform.

|Method|Where you can use it|
|-|-|
|`LoadAsync(folder path)`|Platforms where the CSV files exist as files. Sdp reads them with `File`|
|`LoadAsync(read delegate)`|All platforms. On Android, StreamingAssets is inside the APK and cannot be read with `File`, so use this method. Also use it to read CSV files downloaded from a server|

### Loading with a folder path

```csharp
var staticData = new GameStaticData();
await staticData.LoadAsync(Path.Combine(Application.streamingAssetsPath, "Csv"));
```

### Loading with a read delegate

A read delegate is a function that takes a CSV file name and returns the contents of that file. The file name has the form `{file}.{sheet}.csv`, such as `GameItems.Items.csv`.

```csharp
var staticData = new GameStaticData();
await staticData.LoadAsync(fileName => DownloadTextAsync(csvRootUrl + "/" + Uri.EscapeDataString(fileName)));
```

`csvRootUrl` is the address where the CSV files are, and `DownloadTextAsync` is a function in your project that returns the contents at an address as a string. Write it with `UnityWebRequest`.

- Sdp calls the read delegate once for each CSV file. Even if several tables read the same CSV, Sdp calls it once.
- Every call to the read delegate happens on the thread that called `LoadAsync`. If you called it in `Start`, that is the main thread, so you can use `UnityWebRequest`.
- An exception thrown by the read delegate is included unchanged in the `AggregateException` that `LoadAsync` throws. Sdp does not add the file name, so put the address in the exception that the read delegate throws.
- Create `GameStaticData` once, keep it in a static field or a DI container, and keep using it.

## The main thread and loading

Sdp waits for the `Task` that the read delegate returns, and then continues with CSV parsing and validation. A load was started in `Start` with a read delegate that reads with `UnityWebRequest`, and the thread that runs each piece of work was confirmed in the Unity 2021.3 Editor and in an IL2CPP build.

|Work|Thread it runs on|
|-|-|
|Calling the read delegate|Main thread|
|CSV parsing and validation|Several threads of the thread pool. Tables are loaded in parallel|
|Code after `await staticData.LoadAsync(...)`|Main thread|

The main thread does not stop during the load. After the load finishes, you can write code that handles Unity objects right away.

Before the first load finishes, `Current` is `null`. Do lookups after you `await` `LoadAsync`.

## Viewing logs

Sdp logs the time that a load takes to `Microsoft.Extensions.Logging.ILogger`. To see the time for each table, pass a logger.

First, write a constructor that takes an `ILogger` in `GameStaticData`.

```csharp
public partial class GameStaticData : StaticDataManager<GameStaticData.TableSet>
{
    public GameStaticData(ILogger logger)
        : base(logger)
    {
    }

    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

In a file that has `using UnityEngine;`, `ILogger` conflicts with `UnityEngine.ILogger` and causes a compile error. In such a file, write the full name `Microsoft.Extensions.Logging.ILogger`.

Unity has no class that implements `Microsoft.Extensions.Logging.ILogger`. Pass the logger of the logging library that your project uses, or implement one yourself. [Create the custom logger](https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/custom-provider#create-the-custom-logger) in the Microsoft documentation explains how to implement one.

[Load and lookup](./03-load.md#logs) explains what is logged at each level.

## What to read next

- [Load and lookup](./03-load.md) explains `LoadAsync`, `Current`, and how to reload.
- [Setting up a build pipeline](./05-build-pipeline.md) explains how to run extraction and the load check automatically.
- [Source generator](../reference/source-generator.md) explains the kinds of generated code and how to check them.
- [Installation](../reference/installation.md) explains the files that you get from Releases.

---

[Contents](../README.md)

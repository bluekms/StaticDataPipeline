<!-- source: Docs/ko/guide-code/06-unity.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 在 Unity 中使用

本文档说明如何把 Sdp 添加到 Unity 项目并加载 CSV。记录、表和 `GameStaticData` 的声明方法与服务器相同，建议先完成[入门](../01-getting-started.md)再阅读。

Sdp 读取 CSV 用的是源生成器在生成项目时生成的代码。运行时不通过反射检查类型，因此在 IL2CPP 构建和代码剥离下也能照常工作。不需要 `link.xml`。

已在下列 Unity 版本中确认可以加载和查询。

|Unity|确认过的配置|
|-|-|
|Unity 2021.3|IL2CPP、Managed Stripping Level High 构建|
|Unity 6.3|编辑器和 Mono 构建|

## 操作顺序

第 1 步和第 2 步按 Unity 版本分成了不同的文档。请按所用版本的文档操作，然后回到本文档的第 3 步。

![按 Unity 版本区分的操作顺序。Unity 6.0 及以上依次是添加 Sdp.dll 和依赖 DLL、把源生成器作为分析器添加，低于 Unity 6.0 的版本依次是添加 Sdp.dll 和依赖 DLL、在 Unity 之外生成代码。之后的按 C# 9 编写声明和加载 CSV 相同。](./images/unity-setup-flow.svg)

|Unity|说明第 1 步和第 2 步的文档|
|-|-|
|Unity 6.0 及以上|[在 Unity 6.0 及以上版本中添加 Sdp](./06a-unity-setup-6.md)|
|低于 Unity 6.0|[在低于 Unity 6.0 的版本中添加 Sdp](./06b-unity-setup-before-6.md)|

Sdp 的源生成器在 Roslyn 4.3 及以上的编译器中运行。在 Unity 中，Unity 6.0（版本号 6000.0）是第一个使用 Roslyn 4.3 的版本，所以第 2 步随版本而不同。可以在 Unity 手册的 [Create and use a source generator](https://docs.unity3d.com/Manual/create-source-generator.html) 中选择版本确认。

## 3. 按 C# 9 编写声明

Unity 2021.3 和 Unity 6.3 的编译器最高支持 C# 9，运行时是 .NET Standard 2.1。无论用哪种方法添加源生成器，在此之后出现的语法和类型都要按下表改写。

|不能使用的写法|在 Unity 中|
|-|-|
|类的主构造函数 `class GameStaticData(ILogger logger)`|不写构造函数。需要传入日志记录器时，像[查看日志](#查看日志)那样写普通构造函数|
|没有主体的类 `class ItemTable : StaticDataTable<ItemRecord>;`|写上空大括号的类|
|文件范围的命名空间 `namespace MyGame;`|带大括号的命名空间|
|在参数的 Attribute 中指向同一记录的参数的 `nameof(Kind)`|字符串 `"Kind"`。这是在 Unity 2021.3 中确认的限制|
|`DateOnly`、`TimeOnly`|`DateTime`。前两个类型在 .NET Standard 2.1 中不存在|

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

编译记录需要 `IsExternalInit` 类型，而 Unity 2021.3 和 Unity 6.3 中没有。请在 Unity 项目中放一个下面这样的文件。

```csharp
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit
    {
    }
}
```

## 4. 加载 CSV

提取出的 CSV 放在 `Assets/StreamingAssets` 下。根据平台，有两种读取方法。

|方法|适用范围|
|-|-|
|`LoadAsync(文件夹路径)`|CSV 以文件形式存在的平台。Sdp 用 `File` 读取|
|`LoadAsync(读取委托)`|所有平台。Android 的 StreamingAssets 位于 APK 内，无法用 `File` 读取，因此使用这种方法。从服务器下载的 CSV 也用这种方法读取|

### 用文件夹路径加载

```csharp
var staticData = new GameStaticData();
await staticData.LoadAsync(Path.Combine(Application.streamingAssetsPath, "Csv"));
```

### 用读取委托加载

读取委托是接收 CSV 文件名并返回其内容的函数。文件名是 `GameItems.Items.csv` 这样的 `{文件}.{工作表}.csv` 形式。

```csharp
var staticData = new GameStaticData();
await staticData.LoadAsync(fileName => DownloadTextAsync(csvRootUrl + "/" + Uri.EscapeDataString(fileName)));
```

`csvRootUrl` 是 CSV 所在的地址，`DownloadTextAsync` 是项目中把地址的内容作为字符串返回的函数，用 `UnityWebRequest` 编写。

- Sdp 对每个 CSV 文件只调用一次读取委托。即使有多个表读取同一个 CSV，也只调用一次。
- 读取委托全部在调用 `LoadAsync` 的线程上被调用。如果是在 `Start` 中调用的，那就是主线程，可以使用 `UnityWebRequest`。
- 读取委托引发的异常会原样放进 `LoadAsync` 引发的 `AggregateException`。Sdp 不会附上文件名，所以请在读取委托中把地址写进异常再引发。
- `GameStaticData` 只创建一次，保存在 static 字段或 DI 容器中一直使用。

## 主线程与加载

Sdp 等待读取委托返回的 `Task` 完成后，接着解析并验证 CSV。传入用 `UnityWebRequest` 读取的读取委托并在 `Start` 中加载时，各项操作在哪个线程上执行，已在 Unity 2021.3 的编辑器和 IL2CPP 构建中确认。

|操作|执行的线程|
|-|-|
|调用读取委托|主线程|
|CSV 解析和验证|线程池中的多个线程。各个表并行加载|
|`await staticData.LoadAsync(...)` 之后的代码|主线程|

加载期间主线程不会停顿。加载结束后，可以直接编写操作 Unity 对象的代码。

首次加载结束之前，`Current` 为 `null`。请在对 `LoadAsync` 执行 `await` 之后再查询。

## 查看日志

Sdp 把加载所用的时间写入 `Microsoft.Extensions.Logging.ILogger`。要查看每个表所用的时间，请传入日志记录器。

先在 `GameStaticData` 中写一个接收 `ILogger` 的构造函数。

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

在有 `using UnityEngine;` 的文件中，`ILogger` 会与 `UnityEngine.ILogger` 冲突，产生编译错误。在这样的文件中请写全名 `Microsoft.Extensions.Logging.ILogger`。

Unity 中没有实现 `Microsoft.Extensions.Logging.ILogger` 的类。请传入项目所用日志库的日志记录器，或者自行实现。实现方法在 Microsoft 文档的[创建自定义日志记录器](https://learn.microsoft.com/zh-cn/dotnet/core/extensions/logging/custom-provider#create-the-custom-logger)中说明。

各个级别输出的内容在[加载和查询](./03-load.md#日志)中说明。

## 接下来阅读

- `LoadAsync` 和 `Current` 以及重新加载的方法在[加载和查询](./03-load.md)中说明。
- 自动执行提取和加载检查的方法在[生成管道的配置方法](./05-build-pipeline.md)中说明。
- 生成的代码的种类和确认方法在[源生成器](../reference/source-generator.md)中说明。
- 从 Releases 下载的文件在[安装](../reference/installation.md)中说明。

---

[目录](../README.md)

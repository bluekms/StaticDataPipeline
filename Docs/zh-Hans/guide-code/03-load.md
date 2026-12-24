# 加载和查询

本文档说明如何在程序中加载提取出的 CSV 并查询表。重新加载数据的方法和加载失败时会发生什么也一并介绍。

示例沿用[入门](../01-getting-started.md)的 `GameItems`。

## StaticDataManager 和 TableSet

加载由继承 `StaticDataManager<TableSet>` 的类型负责。要加载的表写成 **TableSet** 记录的参数。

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

声明不符合以下规则时，生成项目时会报错。

- 继承 `StaticDataManager` 的类型声明为 `partial`。
- TableSet 声明为 record，并加上 `partial`。
- TableSet 的表参数不加 `?`。写在 TableSet 中的表总是全部加载。
- TableSet 和表要与继承 `StaticDataManager` 的类型声明在同一个项目中。

传给构造函数的 `ILogger` 会记下加载所用的时间。记录的内容在[日志](#日志)中说明。

## LoadAsync

`LoadAsync` 有两种。

|形式|使用场合|
|-|-|
|`LoadAsync(string csvDir)`|可以按文件路径读取 CSV 文件夹的场合。服务器和 PC 程序属于这一类|
|`LoadAsync(Func<string, Task<string>> readCsvAsync)`|不能按文件路径读取的场合。Unity Android 的 StreamingAssets 和下载得到的数据属于这一类|

传入文件夹路径时，会从该文件夹中为每个表读取 `{文件}.{工作表}.csv`。

```csharp
var staticData = new GameStaticData(logger);
await staticData.LoadAsync("./csv");
```

读取委托接收 CSV 文件名，返回该文件的内容。Sdp 只传入 `GameItems.Items.csv` 这样的文件名，从哪里、怎样读取这个文件由委托决定。

```csharp
await staticData.LoadAsync(fileName => File.ReadAllTextAsync(Path.Combine("./csv", fileName)));
```

- 委托对每个文件调用一次。
- 调用全部发生在调用 `LoadAsync` 的线程上。读取之后的解析和检查不会回到该线程执行。
- 在 Unity 中使用的示例在[在 Unity 中使用](./06-unity.md)中说明。

## 加载顺序

`LoadAsync` 在读取并检查完全部新数据之后，以原子方式替换 `Current`。

![加载顺序。每个表的 CSV 读取和检查、外键检查、StaticDataManager.Validate 依次通过后替换 Current。三个步骤中只要有一个失败，Current 就保持不变。](./images/load-flow.svg)

|顺序|操作|
|-|-|
|1|为 TableSet 的每个表读取 CSV 并创建记录。检查类型、`[Range]`、`[RegularExpression]` 等列的条件以及 `[Key]` 的重复，并调用表的 `Validate`|
|2|所有表加载完后，检查使用了 `[ForeignKey]` 的列的值是否在所指向的表中|
|3|如果继承 `StaticDataManager` 的类型重写了 `Validate`，就调用它|
|4|以原子方式把 `Current` 替换为新的 TableSet，并把所用时间记入日志。读取方拿到的要么是完整的旧 TableSet，要么是完整的新 TableSet|

- 第 1 步以异步方式同时加载各个表。先启动所有表的读取，再一起等待，所以读取一个表的文件期间，其他表的加载不会停下。
- 一个表失败了，其余的表也会加载到底。所以有多个表失败时，可以一次看到全部错误。
- 列的条件在提取 CSV 时和加载时都会检查。即使 CSV 在提取之后被改动，错误的值也会在加载时被查出。

声明外键的方法在[验证表之间的引用](./02-foreign-keys.md)中说明，表的 `Validate` 在[添加记录和表](./01-record-and-table.md)中说明。

### 同时查看多个表的验证

需要同时看多个表的规则，写在继承 `StaticDataManager` 的类型的 `Validate` 中。它收到的是已通过外键检查的 TableSet，所以可以用使用了 `[ForeignKey]` 的列的值去查找其他表的记录。下面的示例是“价格为 0 的道具不能作为任务奖励”这条规则。此项目已在 `RewardItemId` 上使用了 `[ForeignKey("ItemTable", "Id")]`。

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
                throw new InvalidOperationException($"任务 {quest.Id} 的奖励道具 {reward.Id} 价格为 0，不能用作奖励。");
            }
        }
    }
}
```

违反规则时在 `Validate` 中引发异常。引发的异常会原样传到调用 `LoadAsync` 的地方，`Current` 不会被替换。

## 通过 Current 查询

加载的表从 `Current` 中取出。**`Current` 只读取一次并存入变量，再从该变量中取出表**。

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

`Current` 每次读取都返回当时的 TableSet。如果两次读取之间数据被重新加载，就会拿到两个不同的 TableSet。

```csharp
// 如果在这两行之间重新加载了数据，questTable 是旧数据，itemTable 是新数据。
var questTable = staticData.Current.QuestTable;
var itemTable = staticData.Current.ItemTable;
```

![只读取一次 Current 与每个表各读取一次的比较。只读取一次时，处理 A 从当时拿到的 TableSet 中取出 QuestTable 和 ItemTable，因此即使处理过程中数据被重新加载，两个表也都是旧数据。重新加载之后才开始的处理 B，两个表都是新数据。每个表各读取一次时，处理 A 在重新加载之前拿到的 QuestTable 是旧数据，之后拿到的 ItemTable 是新数据。](./images/current-read-once.svg)

- 不在 `GameStaticData` 上另设 `ItemTable` 这样的属性，也是出于同样的原因。读取两次属性就等于读取两次 `Current`。
- 拿到的 TableSet 以及其中的表和记录不会改变。可以在多个线程中同时读取。
- 首次加载完成之前，`Current` 为 `null`。没有专门表示加载是否完成的属性，所以要在第一次 `LoadAsync` 完成之后再开始查询。

同时声明了视图的项目中，`Current` 分为 `Current.Tables` 和 `Current.Views`。在[定义视图](./04-views.md)中说明。

## 重新加载

要重新加载数据，再调用一次 `LoadAsync`。

```csharp
await staticData.LoadAsync("./csv");
```

- 新数据的加载和检查全部完成之后才替换 `Current`。在此之前 `Current` 返回旧数据，所以不必中断服务。
- **重新加载失败时，`Current` 仍是旧数据**。即使提交上来的数据有错，程序也会用最后一次加载成功的数据继续运行。

在 `LoadAsync` 完成之前再次调用同一对象的 `LoadAsync`，后一次调用会以 `InvalidOperationException` 失败。先开始的加载照常进行。

```
LoadAsync 正在执行。不支持并发加载。
```

## 失败时

加载失败时 `LoadAsync` 引发异常。异常因失败的步骤而异。

|失败之处|异常|异常消息的开头|
|-|-|-|
|表加载|`AggregateException`|`一个或多个表加载失败。`|
|外键检查|`AggregateException`|`外键验证失败。`|
|重写的 `Validate`|`Validate` 中引发的异常|自行编写的消息|

`AggregateException` 的 `Message` 是在上述消息后面用括号附上内部异常的消息。错误逐个放在 `InnerExceptions` 中。表加载时每个失败的表一项，外键检查时所指向的表中没有的每个值一项。没有 CSV 文件的表，其错误是 `FileNotFoundException`。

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

`messages` 是要显示在屏幕或编辑器窗口中的消息。加载 `Items` 工作表中有一个 `Price` 为 `2000000` 的 CSV，列表中会有这一条消息。

```
Excel 文件 'GameItems' 的工作表 'Items'（记录 ItemRecord，CSV 第 3 行）：列 'Price' 的值 '2000000' 必须在 '0' 到 '1000000' 之间。
```

- 错误指向的不是 CSV 文件，而是需要修改的 Excel 文件和工作表。行是 CSV 的行号，表头为第 1 行。
- `LoadAsync` 对一个表只报告最先遇到的一个错误。提取工具会显示一个工作表的全部错误。
- **Sdp 把加载失败的错误作为一条 `Error` 日志，记入传给构造函数的 `ILogger`**。其形式在下面的[日志](#日志)中说明。错误的内容已经在日志中，所以不在 `catch` 中再次记入日志。
- 错误消息跟随运行环境的显示语言。本文档的示例为简体中文。

错误消息的完整列表在[验证](../reference/validation.md)中说明。

## 日志

加载时，传给构造函数的 `ILogger` 中会留下以下内容。

|级别|消息|时机|
|-|-|-|
|`Information`|`LoadAsync 完成 (12ms)`|替换 `Current` 之后一次|
|`Error`|`LoadAsync 失败 (12ms，错误 2 个)`|加载失败、引发异常之前一次。从下一行起每行写一个错误|
|`Warning`|`LoadAsync 取消 (12ms)`|错误全部是取消（`OperationCanceledException`）时，代替 `Error` 日志一次。不写错误|
|`Trace`|`表 'ItemTable' 加载完成 (3ms)`|每加载一个表|
|`Trace`|`视图 'QuestRewardView' 构建完成 (1ms)`|每构建一个视图。只在声明了视图的项目中记录|

加载 `Items` 工作表中有一个 `Price` 为 `2000000`、`Heroes` 工作表中有一个 `Level` 为 `high` 的 CSV，会留下如下一条 `Error` 日志。

```
LoadAsync 失败 (12ms，错误 2 个)
Excel 文件 'GameItems' 的工作表 'Items'（记录 ItemRecord，CSV 第 3 行）：列 'Price' 的值 '2000000' 必须在 '0' 到 '1000000' 之间。
Excel 文件 'GameItems' 的工作表 'Heroes'（记录 HeroRecord，CSV 第 3 行）：无法将列 'Level' 的值 'high' 读取为 int 类型。
```

- 每一行错误与异常的 `Message` 相同。是 `AggregateException` 时 `InnerExceptions` 中每项一行，在重写的 `Validate` 中引发的异常也以其消息留下一行。
- 即使有多个错误，日志记录器也只调用一次。
- 读取委托被取消、错误全部是 `OperationCanceledException` 时，不留 `Error` 日志，只以 `Warning` 留下 `LoadAsync 取消 (12ms)` 一行。取消与其他错误并存时，全部写入 `Error` 日志。

要查看每个表所用的时间，把日志的最低级别降到 `Trace`。消息中的名称是 TableSet 和 ViewSet 的参数名。

## 接下来阅读

- 指向其他表的值的列的检查，在[验证表之间的引用](./02-foreign-keys.md)中说明。
- 用加载的表预先构建查询用数据结构的方法，在[定义视图](./04-views.md)中说明。
- 在不能按文件路径读取的环境中加载的示例，在[在 Unity 中使用](./06-unity.md)中说明。
- 把表注册到 DI 容器中使用的方法，在[注册到 DI 容器](./07-dependency-injection.md)中说明。
- `StaticDataManager` 的成员在 [`StaticDataManager`](../reference/classes/StaticDataManager.md) 中说明。
- 生成时出现的 `SDPxxxx` 错误在[诊断代码](../reference/diagnostics.md)中说明。

---

[目录](../README.md)

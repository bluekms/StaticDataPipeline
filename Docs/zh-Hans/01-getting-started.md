<!-- source: Docs/ko/01-getting-started.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 入门

按本文档操作，就能在 C# 运行时加载并查询三个 Excel 工作表的数据。安装在第 1 步说明，不必先读其他文档。

操作到最后，会做出以下内容。

- 含有三个工作表的 Excel 文件 `GameItems.xlsx`
- 为每个工作表各声明一个的记录和表
- 调用一次 `LoadAsync` 就同时加载三个表的 `GameStaticData`
- 在加载好的表中按键查找行并输出的程序

本文档只讲 Sdp 的核心内容。外键和视图等功能在[接下来阅读](#接下来阅读)列出的文档中说明。

## 人要做的事

使用 Sdp 时，需要人亲自制作的只有 Excel 文件和 C# 声明两样。**数据人员**填写 Excel，**代码人员**用 C# 声明记录。只要约定好 Excel 文件名、工作表名和列名，数据人员和代码人员就可以各自工作，不必互相等待。

![使用 Sdp 的顺序。代码人员在第 1 ~ 3 步安装并声明，在第 4 步生成项目。数据人员在第 5 步编写工作表。生成管道的第 6 步“提取 CSV”接收记录和 Excel 并生成 CSV，运行时的第 7 步“加载和查询”接收 CSV 和程序集。](./images/getting-started-flow.svg)

黄色是人亲自制作的步骤，蓝色是 Sdp 处理的步骤。

第 2 ~ 4 步和第 5 步可以同时进行。数据人员和代码人员各自做出的内容在第 6 步汇合，因为提取工具会同时读取记录和 Excel。

## 1. 安装

需要 .NET 10 SDK。

在 [Releases 页面](https://github.com/bluekms/StaticDataPipeline/releases)下载两个文件。

- `Sdp-v<版本>.zip`
- `Sdp.Tools-v<版本>-win-x64.zip`（Linux 上是 `Sdp.Tools-v<版本>-linux-x64.zip`）

创建一个控制台项目。

```bash
dotnet new console -o MyGame
```

把 `Sdp-v<版本>.zip` 解压到 `MyGame/libs` 文件夹。把工具 zip 中的提取工具 `ExcelColumnExtractor.exe` 放到 `MyGame` 文件夹。提取工具在第 6 步使用。

在 `MyGame/MyGame.csproj` 中添加以下内容。

```xml
<ItemGroup>
  <Reference Include="Sdp">
    <HintPath>libs\net10.0\Sdp.dll</HintPath>
  </Reference>
  <Analyzer Include="libs\analyzers\Sdp.SourceGenerator.dll" />
  <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="9.0.7" />
</ItemGroup>
```

- `Sdp.dll` 是定义了 Attribute 以及 `StaticDataTable`、`StaticDataManager` 的库。
- `Sdp.SourceGenerator.dll` 在生成项目时生成读取 CSV 的代码。它不是运行时使用的库，所以用 `<Analyzer>` 指定，**作为分析器**引用。
- `Microsoft.Extensions.Logging.Abstractions` 是 `Sdp.dll` 使用的包。直接引用 dll 时不会一并引用它，所以要单独添加。

本文档要创建的文件夹如下。

```
MyGame/
├── MyGame.csproj
├── ExcelColumnExtractor.exe
├── libs/               解压 Sdp-v<版本>.zip 的文件夹
│   ├── net10.0/
│   │   └── Sdp.dll
│   └── analyzers/
│       └── Sdp.SourceGenerator.dll
├── Program.cs          第 7 步
├── GameStaticData.cs   第 3 步
├── Records/            第 2 步
│   └── GameRecords.cs
├── Excels/             第 5 步
│   └── GameItems.xlsx
└── csv/                在第 6 步生成
```

Releases 中的其他文件以及工具输出消息的语言在[安装](./reference/installation.md)中说明。如果是 Unity 项目，请在完成本文档之后接着阅读[在 Unity 中使用](./guide-code/06-unity.md)。

## 2. 声明记录

创建 `Records/GameRecords.cs`。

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

- **`[StaticDataRecord("文件", "工作表")]`** 的第一个实参是不含扩展名的 Excel 文件名，第二个实参是工作表名。`ItemRecord` 读取 `GameItems.xlsx` 的 `Items` 工作表，提取出的 CSV 是 `GameItems.Items.csv`。
- **参数名就是工作表的表头名**。
- **`partial`** 必须加上，因为源生成器要给手写声明的类型追加代码。记录、表、TableSet 和继承 `StaticDataManager` 的类型都要声明为 `partial`。
- **`sealed`** 必须加在记录上。`sealed` 的记录在比较值时不经过虚调用，对性能有利。漏掉的话，项目生成会因错误而停止。表和继承 `StaticDataManager` 的类型可以不加。
- **`[Key]`** 检查 `Id` 的值是否每行都不同。使用了 `[Key]` 的参数成为查找这条记录的键，源生成器会在表中生成按键查找的 `Get`、`TryGet`。
- **`[Range(0, 1_000_000)]`** 检查 `Price` 的值是否在 0 到 1,000,000 之间。
- **`[RegularExpression(@"^.{1,50}$")]`** 检查 `Title` 的值是否符合正则表达式。这里是 1 ~ 50 个字符。

这三个 Attribute 的检查在第 6 步提取 CSV 时和第 7 步加载时都会执行。因此数据人员可以在提交数据之前，先在自己的 PC 上运行提取工具检查值。

## 3. 声明表和 StaticDataManager

创建 `GameStaticData.cs`。表继承 `StaticDataTable<记录>`，`GameStaticData` 继承 `StaticDataManager<TableSet>`。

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

- 表的主体留空。只这样声明，就能从表的 `Records` 读取工作表的所有记录。`Records` 保持 CSV 中各行的输入顺序。
- `ItemRecord` 有 `[Key]`，所以源生成器会在 `ItemTable` 中生成 `Get(int key)` 和 `TryGet`。没有 `[Key]` 的 `HeroTable`、`QuestTable` 中不会生成。需要按非键列查找时，在表中自行定义索引。方法在[添加记录和表](./guide-code/01-record-and-table.md)中说明。
- `GameStaticData` 要加载的表写成 **TableSet** 记录的参数。新增工作表时，在 TableSet 的参数列表中添加一行。
- 记录、表、TableSet 和 `GameStaticData` 必须在同一个项目中。

## 4. 生成项目

做到这里，就可以生成项目了。

```bash
dotnet build
```

没有 Excel 或 CSV 也能生成。

如果生成因 `SDP` 开头的错误而停止，说明声明有缺陷。最常见的是漏掉了 `partial`。各个错误的含义和修复方法在[诊断代码](./reference/diagnostics.md)中说明。

## 5. 编写工作表

创建 `Excels/GameItems.xlsx`，并建立 `Items`、`Heroes`、`Quests` 三个工作表。每个工作表从 `A1` 开始写一行表头，在下面填写数据。表头照原样使用第 2 步写的参数名。

`Items` 工作表：

|       | **A** | **B**  | **C** | **D**      |
|-------|-------|--------|-------|------------|
| **1** | Id    | Name   | Price | Category   |
| **2** | 1     | Potion | 100   | Consumable |
| **3** | 2     | Sword  | 5000  | Weapon     |
| **4** | 3     | Shield | 4000  | Armor      |

`Heroes` 工作表：

|       | **A** | **B**  | **C** |
|-------|-------|--------|-------|
| **1** | Id    | Name   | Level |
| **2** | 1     | Knight | 10    |
| **3** | 2     | Archer | 8     |

`Quests` 工作表：

|       | **A** | **B**         | **C**        |
|-------|-------|---------------|--------------|
| **1** | Id    | Title         | RewardItemId |
| **2** | 1     | First Steps   | 1            |
| **3** | 2     | Forge a Sword | 2            |

- `Category` 中填写 enum 的成员名。区分大小写。
- 工作表中可以多放一些记录里没有的列，比如备注。提取工具只提取记录需要的列。
- 这个示例的表头很短，记录的架构也简单，手写就行。架构复杂的记录，表头用[标准表头生成工具](./guide-common/standard-header.md)生成后粘贴到工作表中。

## 6. 提取 CSV

在 `MyGame` 文件夹中运行第 1 步下载的提取工具。

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv
```

|参数|含义|
|-|-|
|`--record-path`|记录 `.cs` 文件所在的文件夹|
|`--excel-path`|Excel 文件所在的文件夹|
|`--output-path`|写入 CSV 的文件夹|

在 Linux 上，只需把可执行文件名改为 `ExcelColumnExtractor`。

提取工具在 `csv` 文件夹中为每个工作表生成一个 CSV。文件名的形式是 `{文件}.{工作表}.csv`。

```
csv/
├── GameItems.Items.csv
├── GameItems.Heroes.csv
└── GameItems.Quests.csv
```

`GameItems.Items.csv`：

```
Id,Name,Price,Category
1,Potion,100,Consumable
2,Sword,5000,Weapon
3,Shield,4000,Armor
```

提取工具在生成 CSV 的同时，还会检查记录要求的表头在工作表中是否存在、单元格的值是否符合类型、是否满足 `[Range]` 和 `[RegularExpression]`、enum 的名称是否正确。只要有一项不符，就在日志中记下是哪个工作表的哪一列，然后返回非 0 的退出代码。

请把 `Items` 工作表中的一个 `Price` 改成 `2000000` 再运行一次。这个值超出了 `[Range(0, 1_000_000)]`，所以提取失败。确认之后把值改回去。

## 7. 加载和查询

把 `Program.cs` 改成以下内容。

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

- 把 CSV 文件夹的路径传给 `LoadAsync`，它会加载并验证 TableSet 中的所有表。
- 再次调用 `LoadAsync` 会加载新数据。加载和验证完成之前，仍然可以查询原有的表；完成之后，`Current` 以原子方式替换为新数据。
- 访问表必须只通过 `Current` 这一处。如果把表另外保存起来使用，再次调用 `LoadAsync` 之后，旧数据和新数据可能混在一起。详细内容在[加载和查询](./guide-code/03-load.md)中说明。
- 运行时需要的只有生成好的程序集和 `csv` 文件夹。不需要 Excel 和提取工具。

新增工作表时，添加一个记录、一个表和一个 TableSet 参数，然后重复第 2 步到第 7 步。

## 接下来阅读

|内容|文档|
|-|-|
|编写工作表的方法|[编写工作表](./guide-data/01-sheet.md)|
|提交数据之前检查的方法|[提取并检查数据](./guide-data/02-extract.md)|
|为架构复杂的记录编写表头的方法|[标准表头的生成与使用](./guide-common/standard-header.md)|
|按非键列查询的方法|[添加记录和表](./guide-code/01-record-and-table.md)|
|验证引用其他工作表的值的列|[验证表之间的引用](./guide-code/02-foreign-keys.md)|
|在服务器上重新加载数据的方法|[加载和查询](./guide-code/03-load.md)|
|在 CI 中运行提取的方法|[生成管道的配置方法](./guide-code/05-build-pipeline.md)|
|在 Unity 中使用的方法|[在 Unity 中使用](./guide-code/06-unity.md)|
|Sdp 的优点和工作流程|[简介](./02-introduction.md)|

---

[目录](./README.md)

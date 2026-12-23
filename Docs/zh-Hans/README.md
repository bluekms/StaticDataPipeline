<!-- source: Docs/ko/README.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Sdp 简体中文文档

这里是 **StaticDataPipeline (Sdp)** 的简体中文文档。Sdp 是一个库，用 C# 记录声明验证 Excel 数据，把数据加载到不可变数据结构中，并在内存中高速查询。

本文档由 AI 根据[韩文文档](../ko/README.md)翻译而成。两者内容不一致时，以韩文文档为准。敬请谅解。

- [**数据人员和代码人员不必互相等待**](./02-introduction.md#数据人员和代码人员不必互相等待)。只要约定好文件名、工作表名和列名，数据人员只改 Excel，代码人员只改 C# 声明。
- [**有错误会第一时间告知**](./02-introduction.md#有错误会第一时间告知)。生成项目时、提取 CSV 时、加载数据时都会检查。
- [**用记录声明管理数据规格**](./02-introduction.md#用记录声明管理数据规格)。用 C# 记录和 Attribute 表达类型、列和外键关系，负责加载和验证的代码由源生成器生成。
- [**加载后的数据不会改变**](./02-introduction.md#加载后的数据不会改变)。记录和集合都是不可变的。
- [**在 Unity 中也能运行**](./02-introduction.md#20-的变化)。加载时不使用反射，在 IL2CPP 构建中也可以直接使用。

适合游戏服务器和客户端、模拟工具这类加载一次之后只读取的数据。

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

读取 CSV 的代码和声明中没有的 `Get` 是在生成项目时生成的。包括如何声明 `staticData` 在内的完整示例见[入门](./01-getting-started.md)。

第一次接触的话，请先按[**入门**](./01-getting-started.md)操作一遍。从安装到查询，一页讲完。Sdp 如何提高生产效率、在哪些阶段工作，在[简介](./02-introduction.md)中说明。

需要人亲自做的只有编写 Excel 和 C# 声明两件事，其余的都可以在生成管道中自动执行。[简介](./02-introduction.md#sdp-的工作流程)中有一张图画出了整个流程。

## 目录

### 1. [入门](./01-getting-started.md)

配合简单的示例，把安装、声明、提取、加载、查询操作一遍。

### 2. [简介](./02-introduction.md)

主要优点、2.0 的变化、Sdp 的工作流程。

### 3. 数据人员指南

- [编写工作表](./guide-data/01-sheet.md)
- [提取并检查数据](./guide-data/02-extract.md)
- [标准表头的生成与使用](./guide-common/standard-header.md)

### 4. 代码人员指南

约定好数据结构之后，数据人员和代码人员可以同时推进，不必互相等待。

- [添加记录和表](./guide-code/01-record-and-table.md)
- [验证表之间的引用](./guide-code/02-foreign-keys.md)
- [加载和查询](./guide-code/03-load.md)
- [定义视图](./guide-code/04-views.md)
- [生成管道的配置方法](./guide-code/05-build-pipeline.md)
- [在 Unity 中使用](./guide-code/06-unity.md)
- [注册到 DI 容器](./guide-code/07-dependency-injection.md)

一并阅读的文档：[标准表头的生成与使用](./guide-common/standard-header.md)

### 5. 参考

配合简短的示例查看用法。

- **Attribute**：[`[ColumnName]`](./reference/attributes/ColumnName.md)、[`[DateTimeFormat]`](./reference/attributes/DateTimeFormat.md)、[`[ForeignKey]`](./reference/attributes/ForeignKey.md)、[`[Ignore]`](./reference/attributes/Ignore.md)、[`[Interval]`](./reference/attributes/Interval.md)、[`[Key]`](./reference/attributes/Key.md)、[`[Length]`](./reference/attributes/Length.md)、[`[NoKeyIndex]`](./reference/attributes/NoKeyIndex.md)、[`[NullString]`](./reference/attributes/NullString.md)、[`[Range]`](./reference/attributes/Range.md)、[`[RegularExpression]`](./reference/attributes/RegularExpression.md)、[`[SingleColumnCollection]`](./reference/attributes/SingleColumnCollection.md)、[`[StaticDataRecord]`](./reference/attributes/StaticDataRecord.md)、[`[SwitchForeignKey]`](./reference/attributes/SwitchForeignKey.md)、[`[TimeSpanFormat]`](./reference/attributes/TimeSpanFormat.md)、[比较两列的 Attribute](./reference/attributes/comparison.md)
- **类**：[`StaticDataTable`](./reference/classes/StaticDataTable.md)、[`UniqueIndex`](./reference/classes/UniqueIndex.md)、[`MultiIndex`](./reference/classes/MultiIndex.md)、[`StaticDataManager`](./reference/classes/StaticDataManager.md)、[`StaticDataView`](./reference/classes/StaticDataView.md)
- **支持的类型**：[单值](./reference/types/single-values.md)、[强类型包装和 enum 键](./reference/types/strongly-typed-wrappers.md)、[集合](./reference/types/collections.md)、[嵌套记录](./reference/types/nested-records.md)
- **工具**：[`ExcelColumnExtractor`](./reference/tools/ExcelColumnExtractor.md)、[`StaticDataHeaderGenerator`](./reference/tools/StaticDataHeaderGenerator.md)
- [安装](./reference/installation.md)
- [验证](./reference/validation.md)
- [源生成器](./reference/source-generator.md)
- [诊断代码](./reference/diagnostics.md)

### 6. 按角色的阅读顺序

建议先把[入门](./01-getting-started.md)从头到尾操作一遍，之后需要时再查阅相应的文档。如果想从头按顺序读，可以按角色参考下面的顺序。

- **数据人员**
  1. [简介](./02-introduction.md)
  2. [编写工作表](./guide-data/01-sheet.md)
  3. [提取并检查数据](./guide-data/02-extract.md)
  4. [标准表头的生成与使用](./guide-common/standard-header.md)
- **代码人员**
  1. [简介](./02-introduction.md)
  2. [入门](./01-getting-started.md)
  3. 从[添加记录和表](./guide-code/01-record-and-table.md)到[定义视图](./guide-code/04-views.md)
  4. 记录的架构比较复杂时，阅读[标准表头的生成与使用](./guide-common/standard-header.md)
  5. 项目生成因 `SDPxxxx` 错误而停止时，阅读[诊断代码](./reference/diagnostics.md)
- **生成管道负责人**
  1. [生成管道的配置方法](./guide-code/05-build-pipeline.md)
  2. [`ExcelColumnExtractor`](./reference/tools/ExcelColumnExtractor.md)、[`StaticDataHeaderGenerator`](./reference/tools/StaticDataHeaderGenerator.md)
  3. [验证](./reference/validation.md)
  4. 如果是 Unity 项目，阅读[在 Unity 中使用](./guide-code/06-unity.md)
- **运行时集成负责人**
  1. [加载和查询](./guide-code/03-load.md)
  2. [定义视图](./guide-code/04-views.md)
  3. 如果使用 DI 容器，阅读[注册到 DI 容器](./guide-code/07-dependency-injection.md)
  4. [`StaticDataManager`](./reference/classes/StaticDataManager.md)

### 7. [许可证](./reference/license.md)

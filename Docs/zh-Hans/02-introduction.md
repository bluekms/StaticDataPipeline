<!-- source: Docs/ko/02-introduction.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 简介

**StaticDataPipeline (Sdp)** 是一个库，用 C# 记录声明验证写在 Excel 中的静态数据，把数据加载到不可变数据结构中，并在内存中高速查询。适合游戏服务器和客户端、模拟工具这类加载一次之后只读取的数据。

第一次接触的话，请先按[入门](./01-getting-started.md)操作一遍。本文档说明 Sdp 的优点，以及 Sdp 在哪些阶段工作。

## 主要优点

#### 数据人员和代码人员不必互相等待

约定好 Excel 文件名、工作表名和列名之后，数据人员和代码人员就可以同时工作。工作过程中经常会有一些细小的改动。使用 Sdp，就不必为了逐一对齐这些改动而等对方做完。数据人员只改 Excel，代码人员只改 C# 声明。Excel 和 C# 声明对不上时，提取工具会指出是哪个工作表的哪一列对不上。

#### 有错误会第一时间告知

比起运行程序之后再确认，错误能更早发现，修复花的时间也更少。

- **生成项目时**，源生成器把声明的缺陷报告为 `SDPxxxx` 错误。
- **提取 CSV 时**，提取工具检查单元格的值。在 CI 中运行提取，就能在合并之前发现错误的数据；数据人员也可以先在自己的 PC 上运行一遍。
- **加载数据时**，`LoadAsync` 再次检查单元格的值，检查外键的值，然后构建视图。

#### 用记录声明管理数据规格

用 C# 记录和 Attribute 表达类型、列和外键关系。只凭这些声明就能加载数据并完成验证。负责加载和验证的代码由源生成器在生成项目时自动生成。

#### 相同的声明总是生成相同的代码

把加载数据的代码交给 AI 来写，同样的要求每次得到的代码都可能不同。Sdp 由源生成器读取声明来生成代码，所以声明相同，生成的代码也总是相同。评审时只需要看声明。

#### 加载后的数据不会改变

记录是不可变的，集合也是 `ImmutableArray`、`FrozenSet`、`FrozenDictionary` 这样的不可变类型。加载之后，数据不会被误改。[`FrozenSet`](https://learn.microsoft.com/zh-cn/dotnet/api/system.collections.frozen.frozenset-1) 和 [`FrozenDictionary`](https://learn.microsoft.com/zh-cn/dotnet/api/system.collections.frozen.frozendictionary-2) 是专门为快速查询设计的数据结构。

## 2.0 的变化

1.x 在运行时用反射读取记录。从 2.0 开始，CSV 映射、表加载、外键验证、视图构建全部由源生成器在生成项目时生成的代码完成。

- 运行时不再用反射检查类型，所以加载更快。
- 在 IL2CPP 这样的 AOT 环境和代码剥离下也能照常运行。
- 声明的缺陷在生成项目时就能发现，不用等到运行时。
- 在 Unity 2021 LTS 这样无法运行 Sdp 源生成器的旧版 Unity 中也可以使用。方法在[在 Unity 中使用](./guide-code/06-unity.md)中说明。

## Sdp 的工作流程

需要人亲自做的只有编写 Excel 和 C# 声明两件事。其余的都可以在生成管道中自动执行。

![Sdp 的工作流程。数据人员的 Excel 文件和代码人员的 C# 声明进入生成管道的提取工具，C# 声明还进入项目生成。提取工具生成的 CSV 和项目生成产生的程序集由运行时的 LoadAsync 接收，之后通过 Current 查询数据。](./images/sdp-flow.svg)

黄色是人亲自制作的内容，蓝色是 Sdp 做的事。

- **数据人员**在 Excel 文件中填写数据。
- **代码人员**用 C# 声明记录、表和 `StaticDataManager`。
- **生成管道**用提取工具（`ExcelColumnExtractor`）把 Excel 提取为 CSV，并生成项目得到程序集。生成项目时，源生成器（`Sdp.SourceGenerator`）会生成加载数据的代码。
- **运行时**，`LoadAsync` 加载 CSV，应用程序通过 `Current` 查询表的当前快照。

## 开始使用 Sdp

请把[入门](./01-getting-started.md)这一页从头到尾操作一遍。从安装到查询只讲核心内容，很快就能完成。外键和视图等功能在指南文档中继续介绍。

---

[目录](./README.md)

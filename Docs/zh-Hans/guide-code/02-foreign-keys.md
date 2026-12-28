# 验证表之间的引用

一个工作表的列指向另一个工作表的值时，可以通过声明来检查该值是否确实存在。本文档说明这种声明的方法。检查任务的奖励道具 ID 是否在道具工作表中，就是这样的例子。

## 为什么需要声明

提取工具逐个读取工作表，并不知道其他工作表的值。所以任务工作表里即使填了不存在的道具 ID，提取也会成功。如果什么都不声明，这个错误要等到程序用该 ID 查找道具失败时才会暴露。

在引用的列上使用 `[ForeignKey]` 或 `[SwitchForeignKey]`，Sdp 就会在加载数据时检查所有行的引用。只要有一处不符，加载就会失败，并指出是哪个工作表的哪个值不符。

|Attribute|使用场合|
|-|-|
|`[ForeignKey]`|列始终指向同一个表时|
|`[SwitchForeignKey]`|指向的表随同一记录中另一列的值而变时|

## 声明 `[ForeignKey]`

下面声明让[入门](../01-getting-started.md)的 `QuestRecord.RewardItemId` 指向道具的 `Id`。

```csharp
[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    string Title,
    [ForeignKey("ItemTable", "Id")] int RewardItemId);
```

|实参|含义|
|-|-|
|第一个 `"ItemTable"`|指向的表。填写 **TableSet 的参数名**。不是表的类型名|
|第二个 `"Id"`|该表的记录中被指向的参数的名称|

```csharp
public sealed partial record TableSet(
    ItemTable ItemTable,
    HeroTable HeroTable,
    QuestTable QuestTable);
```

如果把 TableSet 的参数声明为 `ItemTable Items`，就写成 `[ForeignKey("Items", "Id")]`。

可以指向的目标有以下条件。

- 指向的表必须在同一个 TableSet 中。
- 指向的列必须是单值。不能指向集合列。
- 两列的类型必须相同。`int` 列指向 `int` 列。键为 `ItemId(int Value)` 这类强类型包装的表，也可以用包装所包裹类型的列来指向。这时用 `int` 列指向。键为 enum 的表也可以用其他类型的列来指向。这种情况在[指向键为 enum 的表时](#指向键为-enum-的表时)中说明。
- 使用了 `[ForeignKey]` 的 `int` 列不能指向可以没有值的列（`int?`）。反过来，`int?` 列既可以指向 `int` 列，也可以指向 `int?` 列。
- 指向的列可以没有 `[Key]`。像名称列这样的非键列也可以指向。外键检查不需要索引。如果要在程序中用该列快速查找记录，就在相应的表中放置[索引](./01-record-and-table.md#按非键列查找)。
- 也可以指向同一个表的列。前置任务就是这样的例子。
- 一个参数上只使用一个 `[ForeignKey]`。
- 只检查放进 TableSet 的表的记录。没有放进 TableSet 的表，其记录即使声明有误也不会报错。

## 检查的时机和失败时

检查分两次进行。

|时机|检查内容|失败结果|
|-|-|-|
|生成项目时|声明是否正确。表和列的名称、类型|生成因以 `SDP` 开头的错误而停止|
|用 `LoadAsync` 加载时|工作表中填写的值是否在所指向的表中|引发 `AggregateException`，`Current` 不变|

如果在 `Quests` 工作表的某一行填了道具工作表中没有的 `9`，`LoadAsync` 会引发 `AggregateException`。异常的消息以 `外键验证失败。` 开头，不符的值逐个放在 `InnerExceptions` 中。

```
Excel 文件 'GameItems' 的工作表 'Quests'：'ItemTable.Id' 中没有 'QuestRecord.RewardItemId' 的值 '9'。
```

- 消息以需要修改的 Excel 文件和工作表的名称开头。
- 记录中有使用了 `[Key]` 的参数时，还会像 `'QuestRecord[Id=2].RewardItemId'` 这样带上该行的键值。
- 不符的值有多个时，`InnerExceptions` 中每个值各有一项。
- 错误消息跟随运行环境的显示语言。本文档的示例为简体中文。

```csharp
try
{
    await staticData.LoadAsync("./csv");
}
catch (AggregateException exception)
{
    var messages = exception.InnerExceptions
        .Select(inner => inner.Message)
        .ToList();
}
```

`messages` 是要显示在屏幕或编辑器窗口中的消息。错误的内容 Sdp 已经记入日志，所以不在 `catch` 中再次记入日志。日志的形式在[日志](./03-load.md#日志)中说明。

提取工具不做这项检查。要在提交数据之前发现不符的值，需要把提取出的 CSV 加载一次试试。自动完成这件事的方法在[生成管道的配置方法](./05-build-pipeline.md)中说明。

## 可以没有值的列

```csharp
[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    string Title,
    [ForeignKey("ItemTable", "Id")] int RewardItemId,
    [NullString("-")][ForeignKey("QuestTable", "Id")] int? PrevQuestId);
```

没有值的行不检查，只检查有值的行。`PrevQuestId` 是 `int?`，但它指向的 `Id` 列可以是 `int`。

## 集合列

```csharp
[StaticDataRecord("GameItems", "Heroes")]
public sealed partial record HeroRecord(
    int Id,
    string Name,
    [SingleColumnCollection(",")][ForeignKey("ItemTable", "Id")] ImmutableArray<int> StartItemIds);
```

逐个元素检查。在一个单元格中连着填写的集合和分多个单元格填写的集合都一样。

不符的元素在消息中带着编号出现。如果在 `StartItemIds` 单元格中填了 `2,7`，而道具工作表中没有 `7`，就会显示如下。编号从 0 开始。

```
Excel 文件 'GameItems' 的工作表 'Heroes'：'ItemTable.Id' 中没有 'HeroRecord.StartItemIds[1]' 的值 '7'。
```

元素可以没有值的集合（`ImmutableArray<int?>`）也可以使用。没有值的元素会跳过，只检查有值的元素。

## 嵌套记录的参数

嵌套记录的参数也可以使用 `[ForeignKey]`。下面的示例把怪物掉落的道具声明为嵌套记录的集合。

```csharp
public sealed record Drop(
    [ForeignKey("ItemTable", "Id")] int ItemId,
    int Rate);

[StaticDataRecord("GameItems", "Monsters")]
public sealed partial record MonsterRecord(
    [Key] int Id,
    string Name,
    [Length(3)] ImmutableArray<Drop> Drops);
```

`Monsters` 工作表的表头依次是 `Drops[0].ItemId`、`Drops[0].Rate`、`Drops[1].ItemId` 等，每个 `ItemId` 单元格都会检查。报告不符值的消息中会出现与表头相同的路径。如果在 `Drops[2].ItemId` 单元格中填了道具工作表中没有的 `9`，就会显示如下。

```
Excel 文件 'GameItems' 的工作表 'Monsters'：'ItemTable.Id' 中没有 'MonsterRecord[Id=1].Drops[2].ItemId' 的值 '9'。
```

## 指向的表随值而变时

奖励的种类是道具时指向道具工作表、是货币时指向货币工作表，这样的列用 `[SwitchForeignKey]` 声明。每个种类写一行。

```csharp
public enum RewardKind
{
    Item,
    Currency,
}

[StaticDataRecord("GameItems", "Rewards")]
public sealed partial record RewardRecord(
    [Key] int Id,
    RewardKind Kind,
    [SwitchForeignKey(nameof(Kind), "Item", "ItemTable", "Id")]
    [SwitchForeignKey(nameof(Kind), "Currency", "CurrencyTable", "Id")]
    int TargetId,
    int Amount);
```

|实参|含义|
|-|-|
|第一个 `nameof(Kind)`|条件列。同一记录中的参数的名称|
|第二个 `"Item"`|条件列为这个值时应用这一行。用字符串填写，并按条件列的类型读取。enum 填成员名，数值填数字，`bool` 填 `"true"` 或 `"false"`|
|第三个 `"ItemTable"`|此时指向的表。TableSet 的参数名|
|第四个 `"Id"`|该表的记录中被指向的参数的名称|

`Rewards` 工作表如下时，到第 4 行为止都能通过，在第 5 行失败。因为货币工作表中没有 `9`。

|       | **A** | **B**    | **C**    | **D**  |
|-------|-------|----------|----------|--------|
| **1** | Id    | Kind     | TargetId | Amount |
| **2** | 1     | Item     | 1        | 10     |
| **3** | 2     | Currency | 1        | 500    |
| **4** | 3     | Item     | 2        | 1      |
| **5** | 4     | Currency | 9        | 100    |

```
Excel 文件 'GameItems' 的工作表 'Rewards'：'CurrencyTable.Id' 中没有 'RewardRecord[Id=4].TargetId' 的值 '9'（当列 'Kind' 的值为 'Currency' 时）。
```

条件列的值与任何一行都不匹配的行也会失败。如果给 `RewardKind` 添加了 `Exp`，而 `[SwitchForeignKey]` 保持不变，那么在 `Kind` 为 `Exp` 的行会显示如下。

```
Excel 文件 'GameItems' 的工作表 'Rewards'：'RewardRecord[Id=5].TargetId'：没有与列 'Kind' 的值 'Exp' 匹配的 [SwitchForeignKey] 条件。
```

- 同一个参数上使用的 `[SwitchForeignKey]` 必须全部使用相同的条件列。
- 同一个条件值不能写两次。
- 一个参数上不能同时使用 `[ForeignKey]` 和 `[SwitchForeignKey]`。
- 使用了 `[SwitchForeignKey]` 的 `int` 列也可以指向可以没有值的列（`int?`）。所指向的列的值为空的行不在查找范围内。

## 指向键为 enum 的表时

把键声明为 enum 的表，除了相同 enum 类型的列，还可以用数值列和 `string` 列来指向。外键列的单元格按与所指向列的单元格相同的规则读取。键列接受成员名和数值，所以指向键的列也两者都接受。

```csharp
public enum SkillId
{
    Fireball = 1001,
    Heal = 1002,
}

[StaticDataRecord("GameItems", "Skills")]
public sealed partial record SkillRecord(
    [Key] SkillId Id,
    string Name);

[StaticDataRecord("GameItems", "SkillBooks")]
public sealed partial record SkillBookRecord(
    int Id,
    [ForeignKey("SkillTable", "Id")] SkillId Skill,
    [ForeignKey("SkillTable", "Id")] int SkillNumber,
    [ForeignKey("SkillTable", "Id")] string SkillName);
```

|列的类型|单元格中填写的值|查找方式|
|-|-|-|
|`SkillId`|`Heal` 或 `1002`|按与 enum 键单元格相同的规则读取单元格，查找相同的 enum 值。也可以填写 `1003` 这样没有声明为成员的数值|
|`int`|`1002`|查找数值相同的 enum 值。列的类型必须与 enum 的基础类型相同。如果声明为 `enum SkillId : byte`，就用 `byte` 列指向|
|`string`|`Heal` 或 `1002`|按与 enum 键单元格相同的规则读取单元格，查找该 enum 值。成员名的大小写也必须一致。`string` 列在提取时接受任何文字，值是否正确在加载时检查|

如果在 `SkillBooks` 工作表的 `SkillName` 单元格中填了技能工作表中没有的 `Meteor`，就会显示如下。

```
Excel 文件 'GameItems' 的工作表 'SkillBooks'：'SkillTable.Id' 中没有 'SkillBookRecord.SkillName' 的值 'Meteor'。
```

- 在 `[SwitchForeignKey]` 中，各行指向的键的类型可以不同。`int TargetId` 这一列可以同时指向键为 `int` 的道具表和键为 enum 的技能表。
- 键为 `SkillKey(SkillId Value)` 这类包裹 enum 的强类型包装的表也一样。可以用 `SkillKey` 列、`SkillId` 列、数值列、`string` 列来指向，单元格中填写的值也与上表相同。
- 用作键的 enum，必须像 `Fireball = 1001` 这样为每个成员写上值。如果不写值，添加成员或调整成员的顺序时数值就会改变，工作表中填写的数值会指向别的成员。只要有成员没有值，项目生成就会因 `SDP0037` 错误而停止。

### 指向非键的 enum 列时

也可以指向非键的 enum 列，例如声明为 `[Key] int Id, SkillId Skill` 的记录中的 `Skill`。这一列的单元格中只填写成员名，所以指向它的列中也填写成员名。只有数值列才填写成员的数值。

|列的类型|单元格中填写的值|原因|
|-|-|-|
|`SkillId`|`Heal`|规则与所指向列的单元格相同，所以只能填成员名|
|`int`|`1002`|数值列中不能填名称，所以填写成员的数值。所指向的列中必须有该数值对应的成员|
|`string`|`Heal`|规则与所指向列的单元格相同，所以只能填成员名。不能填 `1002`|

- 要用数值列指向的 enum，必须像 `Fireball = 1001` 这样为每个成员写上值。只要有成员没有值，项目生成就会因 `SDP0233` 错误而停止。`SkillId` 列和 `string` 列按名称指向，所以也可以指向没有写值的 enum。
- `string` 列只有在所指向的列带有 `[Key]` 时才接受数值。即使所指向的列本身是指向键的外键列，因而其中存有 `1003` 这样的数值，也只接受成员名。要按数值指向，就直接指向该键所在的表。
- 如果另有记录把 `SkillId` 用作 `[Key]`，`SkillId` 类型的外键列在提取时也接受数值。这是因为提取工具不知道外键指向哪一列。所指向的列中是否有该数值对应的成员，在加载时检查。

## 接下来阅读

- 两个 Attribute 的全部实参以及条件值的填写格式，在 [`[ForeignKey]`](../reference/attributes/ForeignKey.md) 和 [`[SwitchForeignKey]`](../reference/attributes/SwitchForeignKey.md) 中说明。
- 生成项目时出现的 `SDP` 错误的含义和修复方法，在[诊断代码](../reference/diagnostics.md)中说明。
- `LoadAsync` 和 `Current` 在[加载和查询](./03-load.md)中说明。
- 数据人员遇到这个错误时阅读的文档是[提取并检查数据](../guide-data/02-extract.md)。

---

[目录](../README.md)

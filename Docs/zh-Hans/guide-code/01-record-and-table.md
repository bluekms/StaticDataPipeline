<!-- source: Docs/ko/guide-code/01-record-and-table.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 添加记录和表

要在程序中使用一个工作表，需要声明一个记录和一个表。本文档沿用[入门](../01-getting-started.md)的 `GameItems` 示例，说明声明的方法以及在表中查找行的方法。

|声明|作用|
|-|-|
|记录|规定工作表的一行由哪些列组成。列的值必须满足的条件也一并写在这里|
|表|保存加载的全部记录，并提供查找行的方法。可以自行添加索引和验证|
|TableSet|`StaticDataManager` 要加载的表的列表|

## 记录声明

记录声明为使用了 `[StaticDataRecord]` 的 `sealed partial record`。一个参数对应工作表的一列。

```csharp
using Sdp.Attributes;

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    int Price);
```

- 第一个实参是不含扩展名的 Excel 文件名，第二个实参是工作表名。提取出的 CSV 名为 `GameItems.Items.csv`。
- 参数名就是工作表的表头名。大小写也必须一致。
- 工作表中可以有记录里没有的列。提取工具只提取记录中有的列。
- `partial` 必须加上。源生成器会把读取 CSV 的代码追加到这个记录上。
- `sealed` 也必须加上。没有 `sealed` 的 record 每次比较两个值都会产生虚调用。

### 各工作表表头的起始单元格不同时

表头的起始单元格在运行提取工具时用 `--start-cell` 指定。如果只有某个工作表从别的单元格开始，就在该记录的第三个实参中写上单元格地址。

```csharp
[StaticDataRecord("GameItems", "Heroes", "B3")]
public sealed partial record HeroRecord(
    [Key] int Id,
    string Name,
    int Level);
```

写了第三个实参的记录，不管 `--start-cell` 怎么指定，都从该单元格读取。

## 为列添加条件

用参数的类型和 Attribute 规定列的值必须满足的条件。提取 CSV 时和加载数据时都会检查这些条件。

```csharp
public enum ItemCategory
{
    Consumable,
    Weapon,
    Armor,
}

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    [ColumnName("ItemName")] string Name,
    [Range(0, 1_000_000)] int Price,
    ItemCategory Category,
    [NullString("-")] string? Description);
```

这个记录读取的 `Items` 工作表如下。它在[入门](../01-getting-started.md)的工作表基础上，把表头 `Name` 改成了 `ItemName`，并添加了 `Description` 和 `Memo` 两列。

|       | **A** | **B**    | **C** | **D**      | **E**       | **F**        |
|-------|-------|----------|-------|------------|-------------|--------------|
| **1** | Id    | ItemName | Price | Category   | Description | Memo         |
| **2** | 1     | Potion   | 100   | Consumable | Heals 50 HP | 前期奖励     |
| **3** | 2     | Sword    | 5000  | Weapon     | -           |              |
| **4** | 3     | Shield   | 4000  | Armor      | -           | 确认平衡性   |

`Memo` 是记录中没有的列。放在工作表里也不会被提取。

|声明|含义|
|-|-|
|`[ColumnName("ItemName")]`|工作表的表头名与参数名不同时使用。这一列的表头是 `ItemName`|
|`[Range(0, 1_000_000)]`|值必须在 0 到 1,000,000 之间|
|`ItemCategory Category`|类型为 enum 时，在单元格中填写成员名。区分大小写|
|`[NullString("-")] string?`|可以没有值的列。单元格中填 `-` 时读取为 `null`|

- 可以没有值的列，类型要声明为 nullable，并且必须同时使用 `[NullString]`。漏掉的话，项目生成会因错误而停止。
- 不是 nullable 的列不能使用 `[NullString]`。
- 用什么作为没有值的标记，要和数据人员一起商定，并与[编写工作表](../guide-data/01-sheet.md)中给数据人员的说明保持一致。

其他 Attribute 在[目录的“参考”](../README.md#5-参考)中逐一说明。在一列中存放多个值、在记录中放置记录的方法，在[集合](../reference/types/collections.md)和[嵌套记录](../reference/types/nested-records.md)中说明。架构复杂的记录，其表头按[标准表头的生成与使用](../guide-common/standard-header.md)来制作。

## 表声明

表声明为继承 `StaticDataTable<记录>` 的 `partial class`。不添加功能的话，一行就够了。

```csharp
using Sdp.Table;

public partial class ItemTable : StaticDataTable<ItemRecord>;

public partial class HeroTable : StaticDataTable<HeroRecord>;
```

声明的表要写成 TableSet 的参数才会被加载。

```csharp
public partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable);
}
```

- 通过表的 `Records` 读取工作表的全部记录。`Records` 是 `ImmutableArray<ItemRecord>`，保持 CSV 的行顺序。
- 表直接继承 `StaticDataTable<记录>`。经由其他类继承的话，项目生成会因错误而停止。
- 不声明构造函数时，由源生成器创建。自行声明时，声明为接收一个 `ImmutableArray<记录>` 的构造函数。
- 记录、表和 TableSet 声明在同一个项目中。

加载的方法在[加载和查询](./03-load.md)中说明。

## 按键查找

在记录的一个参数上使用 `[Key]`，源生成器就会在表中创建 `Get` 和 `TryGet`。表里不需要另外写什么。

```csharp
var tables = staticData.Current;

var sword = tables.ItemTable.Get(2);

if (tables.ItemTable.TryGet(99, out var item))
{
    Console.WriteLine(item.Name);
}
```

|方法|键不存在时|
|-|-|
|`Get(key)`|引发 `KeyNotFoundException`|
|`TryGet(key, out record)`|返回 `false`|

`Get` 引发的异常，消息如下。

```
在 'ItemRecord' 中找不到键 '99'。
```

- `[Key]` 在每个记录中只能用于一个参数，不能用于 nullable 参数。
- 使用了 `[Key]` 的列，每行的值必须不同。同一个值出现两次时，提取和加载都会失败。
- 对于没有 `[Key]` 的记录，源生成器不会在它的表中创建 `Get` 和 `TryGet`。
- 如果表中已经自行声明了接收键类型的 `Get` 或 `TryGet`，就不会再创建。

### 不创建键索引

有键但用不着按键查找的表，使用 `[NoKeyIndex]`。这样不会创建 `Get` 和 `TryGet`，内存和加载时间都会省下一个索引的量。

```csharp
[NoKeyIndex]
public partial class HeroTable : StaticDataTable<HeroRecord>;
```

即使使用了 `[NoKeyIndex]`，键值是否重复仍会照常检查。

## 按非键列查找

要按非键列查找，就在表中自行放置索引。索引有两种。

|索引|适用情况|`Get` 的结果|
|-|-|-|
|`UniqueIndex<键, 记录>`|每行的值都不同的列|一个记录。没有时为 `KeyNotFoundException`|
|`MultiIndex<键, 记录>`|有多行值相同的列|记录列表。没有时为空列表|

下面的表按名称查找一个道具，按分类查找多个道具。

```csharp
using System.Collections.Immutable;
using Sdp.Table;

public partial class ItemTable : StaticDataTable<ItemRecord>
{
    private readonly UniqueIndex<string, ItemRecord> byName;
    private readonly MultiIndex<ItemCategory, ItemRecord> byCategory;

    public ItemTable(ImmutableArray<ItemRecord> records)
        : base(records)
    {
        byName = new UniqueIndex<string, ItemRecord>(records, x => x.Name);
        byCategory = new MultiIndex<ItemCategory, ItemRecord>(records, x => x.Category);
    }

    public ItemRecord GetByName(string name)
    {
        return byName.Get(name);
    }

    public IReadOnlyList<ItemRecord> GetByCategory(ItemCategory category)
    {
        return byCategory.Get(category);
    }
}
```

```csharp
var shield = tables.ItemTable.GetByName("Shield");
var weapons = tables.ItemTable.GetByCategory(ItemCategory.Weapon);
```

- 索引在构造函数中创建。构造函数接收一个 `ImmutableArray<ItemRecord>` 并传给 `base`。
- 由 `[Key]` 创建的 `Get`、`TryGet` 在自行放置了索引的表中照样可以使用。
- `UniqueIndex` 也有 `TryGet`。对于可能没有值的查询，对外提供 `TryGet`。
- `UniqueIndex` 在创建时检查值是否重复。同名的道具有两个时会引发 `InvalidOperationException`，加载失败。`LoadAsync` 会把这个异常放进 `AggregateException` 的 `InnerExceptions` 中引发。

```
'ItemRecord' 中的键 'Sword' 重复。
```

## 在表中进行的额外验证

单个列的值用 `[Range]` 这样的 Attribute 检查。需要同时看多行的规则无法用 Attribute 写出，因此重写表的 `Validate` 来检查。违反规则时引发异常。

下面的示例检查每个分类是否至少有一个道具。

```csharp
public partial class ItemTable : StaticDataTable<ItemRecord>
{
    protected override void Validate()
    {
        foreach (var category in Enum.GetValues<ItemCategory>())
        {
            if (!Records.Any(x => x.Category == category))
            {
                throw new InvalidOperationException($"没有 '{category}' 分类的道具。");
            }
        }
    }
}
```

- `Validate` 在表创建之后立即被调用。引发异常时加载失败。引发的异常在 `LoadAsync` 引发的 `AggregateException` 的 `InnerExceptions` 中。
- `Validate` 只在加载时执行。提取工具不做这项检查。能用单个列检查的规则要用 Attribute 声明，数据人员才能在提取时提前确认。
- 指向其他表的值的列不用 `Validate`，而是用 `[ForeignKey]` 检查。方法在[表之间的引用验证](./02-foreign-keys.md)中说明。

## 接下来阅读

- 指向其他工作表的值的列，在[表之间的引用验证](./02-foreign-keys.md)中说明。
- 加载和重新加载已声明的表的方法，在[加载和查询](./03-load.md)中说明。
- 把多个表组合起来查询的方法，在[视图定义](./04-views.md)中说明。
- 表和索引的全部成员，在 [`StaticDataTable`](../reference/classes/StaticDataTable.md)、[`UniqueIndex`](../reference/classes/UniqueIndex.md)、[`MultiIndex`](../reference/classes/MultiIndex.md) 中说明。
- 提取和加载时所做检查的完整列表，在[验证](../reference/validation.md)中说明。
- 生成项目时出现的 `SDP` 错误的含义和修复方法，在[诊断代码](../reference/diagnostics.md)中说明。

---

[目录](../README.md)

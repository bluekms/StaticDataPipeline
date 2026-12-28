# 提取并检查数据

本文档说明修改工作表之后、提交之前，如何在自己的 PC 上运行提取工具来检查数据。提取工具在生成 CSV 的同时会检查表头和单元格的值，所以运行一下就能马上知道哪里写错了。

![修改并检查工作表的顺序。修改工作表之后运行提取工具。成功就提交数据，出现错误就再次修改工作表。](./images/extract-check-flow.svg)

## 准备工作

|所需内容|说明|
|-|-|
|提取工具 `ExcelColumnExtractor.exe`|只有一个可执行文件。不安装 .NET 也能运行。下载方法在[安装](../reference/installation.md)中说明|
|记录文件夹|代码人员声明记录的 `.cs` 文件所在的文件夹。请把代码存储库更新到最新|
|Excel 文件夹|要检查的 `.xlsx` 文件所在的文件夹|

## 运行

把三个文件夹告诉提取工具，然后运行。

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv
```

|参数|含义|
|-|-|
|`--record-path`|记录 `.cs` 文件所在的文件夹|
|`--excel-path`|Excel 文件所在的文件夹|
|`--output-path`|写入 CSV 的文件夹|

如果项目的表头不是从 `A1` 开始，请用 `--start-cell` 指定架构中定好的单元格。

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv --start-cell B3
```

- **Excel 文件开着的时候也可以运行**。不过只会读取已保存的内容。修改之后请先保存再运行。
- 每次用的都是同一条命令，做成 `.bat` 文件之后双击就能运行。

```bat
@echo off
ExcelColumnExtractor.exe --record-path .\Records --excel-path .\Excels --output-path .\csv
pause
```

## 成功时

最后一行会显示完成消息。

```
[Information] 提取完成 (1061ms)
```

实际输出中每一行前面都带有时间。本文档的示例中去掉了时间。

输出文件夹中会为每个工作表生成 `{文件}.{工作表}.csv`。打开可以看到里面只有程序使用的列。

```
Id,Name,Price,Category
1,Potion,100,Consumable
2,Sword,5000,Weapon
3,Shield,4000,Armor
```

## 怎样看错误

错误以哪个 Excel 文件的哪个工作表开头。如果问题出在单元格的值上，还会一并给出单元格地址和表头名。提取工具会报告找到的所有错误，所以运行一次就能看到所有需要修改的地方。

```
[Error] Excel 文件 'GameItems' 的工作表 'Items'（记录 ItemRecord）：单元格 D3 ('Price') 的值 '2000000' 必须在 '0' 到 '1000000' 之间。
[Error] Excel 文件 'GameItems' 的工作表 'Items'（记录 ItemRecord）：单元格 E3 ('Category') 的值 'weapon' 必须是 enum 'ItemCategory' 的成员。
[Error] Excel 文件 'GameItems' 的工作表 'Items'（记录 ItemRecord）：无法将单元格 D4 ('Price') 的值 '四千' 读取为 int 类型。
[Error] 提取失败。出错的记录 1 个。没有写入任何 CSV 文件。
```

这些错误的意思是，`GameItems.xlsx` 的 `Items` 工作表中，单元格 D3、E3、D4 的值有误。请修改这三个单元格并保存，然后再次运行。

- 错误按 Excel 文件名、工作表名的顺序显示。同一个工作表中，先按行、列的顺序显示单元格值的错误，键重复的错误显示在后面。
- 只要有一个错误，就不会生成任何 CSV。
- 表头有误的工作表只报告表头错误，单元格的值要等表头改好之后才检查。因此修复错误之后再次运行，可能会出现别的错误。请重复操作，直到显示完成消息。

错误消息跟随 PC 的显示语言。会以中文（简体、繁体）、英语、日语、韩语显示，其他语言下以英文显示。本文档的示例为简体中文。固定语言的方法在[安装](../reference/installation.md#工具输出消息的语言)中说明。

### 常见错误

|错误|原因|修复方法|
|-|-|-|
|`工作表中没有表头 'Price'。`|程序使用的列不在工作表中，或者表头名不一致|把表头名改成架构中定好的名称。错误下方会并排列出工作表表头和记录表头，可以对照着看|
|`表头的大小写不一致。记录表头：'Price'，工作表表头：'price'`|表头的大小写不一致|改成和记录表头相同|
|`单元格 E3 ('Category') 的值 'weapon' 必须是 enum 'ItemCategory' 的成员。`|在 enum 列中填写了列表中没有的名称。多数情况是大小写不一致。如果填的是数值，那么这一列既不是键列，也不是指向键列的列，只能填写名称|改成架构中定好的名称|
|`单元格 A3 ('Id') 的值 'Lightning' 必须是 enum 'SkillId' 的成员或其基础类型 (int) 的整数。`|在键列或指向键列的 enum 列中填写了既不是名称也不是数值的值。括号中的类型容纳不了的数值、前后有空白的值也会导致这个错误|改成架构中定好的名称或数值|
|`无法将单元格 D3 ('Price') 的值 '五千' 读取为 int 类型。`|在数值列中填写了不是数值的值|改成数值|
|`单元格 D3 ('Price') 的值 '2000000' 必须在 '0' 到 '1000000' 之间。`|值超出了架构中定好的范围|改成范围内的值。如果需要调整范围，请告知代码人员|
|`列 'Tags[3]' 超过了为 'Tags' 用 [Length] 声明的最大个数（3）。`|存放多个值的列，带编号的列比架构中定好的个数多|删掉多出的带编号的列。如果需要更多，请告知代码人员|
|`键列 'Id' 的值 '1' 在第 2 行和第 3 行重复。`|每行都必须不同的列中，同一个值出现了两次|修改其中一个值|
|`键列 'Id' 的值 '1', '01' 在第 2 行和第 4 行重复。`|填写的文字不同，但程序会读成同一个值。数值列中的 `1` 和 `01` 就是这样|修改其中一个值|
|`Excel 文件 'GameItems' 中没有工作表 'Items'。该 Excel 文件中的工作表：Item`|工作表名和架构中定好的名称不一致|修改工作表名|

找不到表头的错误如下所示。如果工作表表头是空的，请检查表头的起始单元格是否正确。

```
[Error] Excel 文件 'GameItems' 的工作表 'Items'（记录 ItemRecord）：工作表中没有表头 'Price'。
表头行的起始单元格：A1
工作表表头：{ Id, Name, Memo, Cost, Category, Tags }
记录表头：{ Id, Name, Price, Category, Tags }
```

### 记录一侧的错误

有时错误指向的不是工作表，而是记录声明。这时工作表中没有需要修改的地方，请把错误消息转给代码人员。

## 提取工具不检查的内容

**指向其他工作表的值的列，提取工具不做检查**。比如检查任务的奖励道具 ID 是否确实存在于道具工作表中。提取工具是一个一个地读取工作表的，所以不知道其他工作表中的值。

这项检查在加载数据时进行。如果提取成功了，提交之后却出现这种错误，请把指向方和被指向方两个工作表的值一起检查。错误的形式和提取工具的相同，会指出是哪个工作表的哪个值。

```
Excel 文件 'GameItems' 的工作表 'Quests'：'ItemTable.Id' 中没有 'QuestRecord.RewardItemId' 的值 '9'。
```

## 接下来阅读

- 提取工具的所有选项在 [`ExcelColumnExtractor`](../reference/tools/ExcelColumnExtractor.md) 中说明。
- 提取和加载时所做检查的完整列表在[验证](../reference/validation.md)中说明。
- 表头很长的工作表，请阅读[标准表头的生成与使用](../guide-common/standard-header.md)。

---

[目录](../README.md)

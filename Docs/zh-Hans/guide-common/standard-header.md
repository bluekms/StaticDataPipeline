<!-- source: Docs/ko/guide-common/standard-header.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 标准表头的生成与使用

本文档说明如何用标准表头生成工具为架构复杂的记录生成表头，并放入工作表。数据人员和代码人员都需要阅读。

## 标准表头

Sdp 按名称把工作表的列映射到记录的参数。名称相同，这一列的数据就进入这个参数。

数据在工作表中是分成多列填写的，但程序会把这些列组合成记录中的记录、数组之类的数据结构来使用。用列名表达各列进入数据结构的哪个位置，这就是**标准表头**。

数据结构简单时，把列名写得和参数名相同就够了。

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    int Price);
```

|       | **A** | **B**  | **C** |
|-------|-------|--------|-------|
| **1** | Id    | Name   | Price |
| **2** | 1     | Potion | 100   |

这样的表头手写就可以。

像科目和分数这样，多个列构成一组，而这个组又重复出现时，表头就会变长。下面的示例中，一个学生有两组或三组科目和分数。

```csharp
[StaticDataRecord("StudentReport", "Grades")]
public sealed partial record StudentRecord(
    [Key] int Id,
    string Name,
    [Length(2, 3)] ImmutableArray<SubjectScore> Subjects);

public sealed partial record SubjectScore(string Subject, int Score);
```

|       | **A** | **B** | **C**               | **D**             | **E**               | **F**             | **G**               | **H**             |
|-------|-------|-------|---------------------|-------------------|---------------------|-------------------|---------------------|-------------------|
| **1** | Id    | Name  | Subjects[0].Subject | Subjects[0].Score | Subjects[1].Subject | Subjects[1].Score | Subjects[2].Subject | Subjects[2].Score |
| **2** | 1     | Alice | Math                | 90                | English             | 85                | Science             | 88                |

生成标准表头的规则如下。

|记录的声明|标准表头|
|-|-|
|单值参数|参数名|
|嵌套记录|像 `Parent.Child` 这样用 `.` 连接|
|分开写在多个单元格中的集合|像 `Name[0]`、`Name[1]` 这样加上编号。元素是记录时，接成 `Subjects[0].Subject`、`Subjects[0].Score`|
|在一个单元格中连着写的集合（`[SingleColumnCollection]`）|一个参数名|
|列名和参数名不同时（`[ColumnName]`）|写在 `[ColumnName("工作表的列名")]` 中的名称|

组的参数增加，或者组的数量变化时，表头必须从头重新对齐。这件事由**标准表头生成工具** `StaticDataHeaderGenerator` 代劳。

## 生成表头

标准表头生成工具读取记录 `.cs` 文件，把标准表头生成为 Markdown 文档。请在记录声明完成之后运行。可执行文件和提取工具在同一个工具 zip 中。

生成单个记录的表头时使用 `header` 命令。

```bash
./StaticDataHeaderGenerator.exe header --record-path ./Records --record-name StudentRecord --output-file ./Headers/Student.md
```

|参数|含义|
|-|-|
|`header`|生成单个记录的表头的命令|
|`--record-path`|记录 `.cs` 文件所在的文件夹|
|`--record-name`|要生成表头的记录的名称|
|`--output-file`|写入表头的 Markdown 文件。省略时只输出到控制台|

会生成 `./Headers/Student.md`。

````markdown
# StaticDataHeaderGenerator Results

## StudentRecord
- Excel File: `StudentReport.xlsx`
- Sheet Name: `Grades`

### Headers (List)
- Id
- Name
- Subjects[0].Subject
- Subjects[0].Score
- Subjects[1].Subject
- Subjects[1].Score
- Subjects[2].Subject
- Subjects[2].Score

### Headers (TSV)
```
Id	Name	Subjects[0].Subject	Subjects[0].Score	Subjects[1].Subject	Subjects[1].Score	Subjects[2].Subject	Subjects[2].Score
```
````

- `Headers (List)` 是每行写一个表头的列表。用于目视检查。
- `Headers (TSV)` 是用制表符连接各表头的一行。用于粘贴到工作表中。

要一次生成所有使用了 `[StaticDataRecord]` 的记录的表头，使用 `all-header` 命令。会在一个文件中为每个记录各生成一节。

```bash
./StaticDataHeaderGenerator.exe all-header --record-path ./Records --output-file ./Headers/AllHeaders.md
```

|参数|含义|
|-|-|
|`all-header`|生成所有使用了 `[StaticDataRecord]` 的记录的表头的命令|
|`--record-path`|记录 `.cs` 文件所在的文件夹|
|`--output-file`|写入表头的 Markdown 文件|

架构变更后修改了记录的话，要重新生成表头。把生成的文件始终放在同一个位置，任何人都能在那个文件中找到最新的表头。

## 粘贴到工作表

1. 打开生成的 Markdown 文件，复制相应记录的 `Headers (TSV)` 下面的那一行。上下的 ` ``` ` 行不要复制。
2. 在 Excel 文件的相应工作表中，选中表头的起始单元格这一个单元格。
3. 粘贴。每遇到一个制表符就移到下一个单元格，填满一行表头。

粘贴之后，请检查表头和它下面的数据是否对得上。标准表头生成工具按记录的声明顺序生成表头，并不了解工作表中的数据。以下情况下，把一整行直接粘贴进去，表头和数据就会错位。

- 工作表的列顺序和记录的参数顺序不同
- 中间夹有记录中没有的列，比如备注

这时可以对照 `Headers (List)` 给每一列写上对应的表头，或者粘贴之后把数据列的顺序调整得和表头一致。提取工具按表头名查找列，所以列的顺序采用哪一种都可以。

标准表头中的列必须全部在工作表中。只要缺一个，提取就会失败，提取工具会指出缺少哪个表头。如果有的列数据还没有准备好，请先和数据人员商量好。

## 表头确定之前先填数据

即使记录声明还没有完成，也可以先填数据。方法是在表头行的上方加一行，写上容易辨认的临时名称。

如果把标准表头的起始单元格定为 B3，工作表可以这样安排。

|       | **A** | **B**  | **C** | **D**    | **E**    | **F**    | **G**    |
|-------|-------|--------|-------|----------|----------|----------|----------|
| **1** |       | 成绩单 |       |          |          |          |          |
| **2** |       | 编号   | 姓名  | 数学科目 | 数学分数 | 英语科目 | 英语分数 |
| **3** |       |        |       |          |          |          |          |
| **4** |       | 1      | Alice | Math     | 90       | English  | 85       |
| **5** |       | 2      | Bob   | Math     | 70       | English  | 95       |

- 第 2 行是给人看的临时名称。提取工具不读取表头行上方的行。
- 第 3 行是放标准表头的位置。记录完成之后，把生成的表头粘贴到单元格 B3。
- 标准表头生成工具会生成最大个数即三组的表头。像这个工作表这样只有两个科目时，粘贴之后要删掉 `Subjects[2].Subject`、`Subjects[2].Score` 这两个表头。
- 从第 4 行开始填写数据。
- 要把标准表头的起始单元格告诉提取工具。这个工作表是 `--start-cell B3`。写着临时名称的第 2 行不是表头。

粘贴标准表头之后，第 2 行也可以原样保留。这样可以看第 2 行来辨认各列，不必去看很长的标准表头。

## 集合的个数和表头

分开写在多个单元格中的集合，`[Length]` 的写法不同，标准表头生成工具生成的表头的组数也不同。

|声明|标准表头生成工具生成的表头|工作表中可以放的组|
|-|-|-|
|`[Length(3)]`|从 `[0]` 到 `[2]` 共三个|正好三个|
|`[Length(1, 3)]`|最大个数即三个|一到三个。不用的组的表头要删掉|
|没有 `[Length]`|只有第一组 `[0]`|一个以上。根据需要接着写 `[1]`、`[2]`|

- 编号必须从 0 开始连续，不能有缺号。
- `[0]` 必须存在。可以没有列的集合，要像 `[Length(0, 3)]` 这样把最小值声明为 0。
- 工作表中的组超过声明的个数时，提取失败。
- 像 `[Length(3, 3)]` 这样最小值和最大值相同的声明是错误的。请写成 `[Length(3)]`。
- `[Length]` 也可以用于在一个单元格中连着写的集合。这时表头不变，提取工具会检查单元格中所写值的个数。

## 架构变更时

架构变更时，要同时修改记录和工作表的表头。如果是组的构成或个数这类数据结构上的变化，请重新生成标准表头，并反映到工作表的表头行中。

工作表的表头和记录对不上时，提取工具会给出提示。除了指出缺少哪个表头，还会并排显示工作表表头和记录表头。下面示例中的粗体字是本文档为标出两者的不同之处而加的。

<pre>
[Error] Excel 文件 'StudentReport' 的工作表 'Grades'（记录 StudentRecord）：工作表中没有表头 'Subjects[0].Subject'。
表头行的起始单元格：A1
工作表表头：{ Id, Name, <b>数学科目</b>, Subjects[0].Score, Subjects[1].Subject, Subjects[1].Score, Subjects[2].Subject, Subjects[2].Score }
记录表头：{ Id, Name, <b>Subjects[0].Subject</b>, Subjects[0].Score, Subjects[1].Subject, Subjects[1].Score, Subjects[2].Subject, Subjects[2].Score }
</pre>

## 接下来阅读

- 标准表头生成工具的所有选项在 [`StaticDataHeaderGenerator`](../reference/tools/StaticDataHeaderGenerator.md) 中说明。
- 声明集合和嵌套记录的方法在[集合](../reference/types/collections.md)和[嵌套记录](../reference/types/nested-records.md)中说明。
- 修改工作表之后进行检查的方法在[提取并检查数据](../guide-data/02-extract.md)中说明。

---

[目录](../README.md)

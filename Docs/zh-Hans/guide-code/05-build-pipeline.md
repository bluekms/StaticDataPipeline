<!-- source: Docs/ko/guide-code/05-build-pipeline.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 生成管道的配置方法

本文档说明如何配置生成管道，让 Sdp 的检查在每次提交数据或代码时自动执行。Sdp 并不要求使用生成管道。本文档中的步骤都与手动运行的命令相同，无论使用哪种 CI 产品，都可以改成运行 shell 命令的步骤。

## 可以自动执行的内容

Sdp 的检查分为三个时间点。依次执行这三个步骤，就能在部署之前查出数据和代码中的全部错误。

|步骤|执行|错误|
|-|-|-|
|1. 生成项目|`dotnet build`|<ul><li>记录、表、TableSet 声明的缺陷</li><li>视图、ViewSet 声明的缺陷</li></ul>|
|2. 提取 CSV|`ExcelColumnExtractor`|<ul><li>工作表中没有的表头</li><li>与类型不符的单元格值</li><li>超出 `[Range]` 等条件的值</li><li>重复的键</li></ul>|
|3. 加载检查|调用一次 `LoadAsync` 的测试|<ul><li>所指向的值在其他工作表中不存在的外键</li><li>不符合 `Validate` 中所写规则的数据</li><li>构建视图时发生的错误</li></ul>|

三个步骤在失败时都会返回非 0 的退出代码，因此管道会停在失败的那一步。

## 准备工作

|需要的东西|说明|
|-|-|
|.NET SDK|用来生成项目并运行测试|
|提取工具 `ExcelColumnExtractor`|只有一个可执行文件，不安装 .NET 也能运行。Windows 版和 Linux 版是分开的，下载方法在[安装](../reference/installation.md)中说明|
|记录文件夹和 Excel 文件夹|如果两个文件夹位于不同的存储库，请把两个都获取下来|

本文档中的命令以[入门](../01-getting-started.md)的 `MyGame` 文件夹为基准。可执行文件名按 Windows 书写，在 Linux 上请去掉 `.exe`。

## 1. 生成项目

```bash
dotnet build
```

声明有缺陷时，生成会因以 `SDP` 开头的错误而停止。这一步没有 Excel 和 CSV 也能执行，所以放在最前面。各个错误的含义在[诊断代码](../reference/diagnostics.md)中说明。

## 2. 提取 CSV

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv
```

|参数|含义|
|-|-|
|`--record-path`|记录 `.cs` 文件所在的文件夹|
|`--excel-path`|Excel 文件所在的文件夹|
|`--output-path`|写入 CSV 的文件夹。不存在时会创建|

这条命令与数据人员在自己的 PC 上运行的命令相同。错误的读法在[提取并检查数据](../guide-data/02-extract.md)中说明。

### 退出代码

|退出代码|含义|
|-|-|
|`0`|提取成功，已写入 CSV|
|`1`|失败。工作表或记录有错误，或者参数不正确，或者指定的路径不存在|

- **只要有一个错误，就一个 CSV 也不会写入**。不会出现只有部分工作表被重新提取的文件夹进入下一步的情况。
- 输出文件夹中原有的旧 CSV 在提取失败后仍会原样保留。如果不检查退出代码就进入下一步，用到的就是旧 CSV，因此请把管道配置成退出代码不为 0 时停止。

### 按文件夹划分提取结果

指定 `--version` 后，提取工具会在输出文件夹下创建该名称的文件夹，并把 CSV 写到那里。想按生成编号或日期分开保存结果时使用。

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv --version 1.2.0
```

|参数|含义|
|-|-|
|`--version`|要在输出文件夹下创建的文件夹名称。本例中 CSV 写入 `./csv/1.2.0`|
|`--force`|即使 `--version` 指定的文件夹中已有文件，也会覆盖|

如果 `--version` 指定的文件夹中已有文件，提取工具不会覆盖，而是直接失败。需要用同一名称重新提取时，请同时指定 `--force`。

### 日志

提取工具把日志输出到控制台。用 `--log-path` 指定文件夹后，还会写入文件。

日志的消息跟随运行管道的 OS 的显示语言。把日志固定为一种语言的方法在[安装](../reference/installation.md#工具输出消息的语言)中说明。

## 3. 加载检查

外键、视图这类需要与其他工作表的值对照的检查，提取工具不做，而是在加载数据时做。用代码编写的 `Validate` 也只在加载时执行。只在加载时做的检查如下。

- 使用了 `[ForeignKey]` 和 `[SwitchForeignKey]` 的列的值是否存在于所指向的表中
- 在表中重写的 `Validate`
- 在继承 `StaticDataManager` 的类型中重写的 `Validate`
- 视图的构造函数和在视图中重写的 `Validate`

添加一个把提取出的 CSV 加载一次的测试，这些检查也就能在部署之前执行。

```csharp
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class StaticDataLoadTests
{
    [Fact]
    public async Task ExtractedCsv_Loads()
    {
        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);

        await staticData.LoadAsync("./csv");
    }
}
```

```bash
dotnet test
```

- `LoadAsync` 会加载并验证 TableSet 中的所有表。如果有 ViewSet，还会构建并验证所有视图。有错误时会引发异常，测试随之失败。
- 请根据运行测试的位置修改 `"./csv"`，使它指向第 2 步的输出文件夹。
- 如果没有单独的测试项目，在程序的启动代码中调用 `LoadAsync` 也能做同样的检查。不过这样要到部署之后才会发现错误。

外键错误的形式与提取工具的错误相同，会指出是哪个工作表的哪个值。

```
Excel 文件 'GameItems' 的工作表 'Quests'：'ItemTable.Id' 中没有 'QuestRecord.RewardItemId' 的值 '9'。
```

外键的声明方法在[验证表之间的引用](./02-foreign-keys.md)中说明，加载时做的检查和异常在[加载和查询](./03-load.md)中说明。

## 提取出的 CSV 的存放位置

提取出的 CSV 放在哪里，Sdp 不作规定。只要程序能从传给 `LoadAsync` 的文件夹中读到 CSV 即可。通常从下面几种做法中选一种。

- 与生成的程序集一起部署。
- 提交到存储库，与代码一起管理版本。
- 按版本上传到存储库之外的存储位置，程序启动时下载。

Unity 项目中 CSV 的存放位置在[在 Unity 中使用](./06-unity.md)中说明。

## 可选：更新标准表头文件

如果团队中有架构复杂的记录，也可以在管道中重新生成标准表头文件。每次记录发生变化时运行下面的命令，并把结果始终放在同一个位置，这样修改工作表的人不必亲自运行表头生成工具，也能找到最新的表头。

```bash
./StaticDataHeaderGenerator.exe all-header --record-path ./Records --output-file ./Headers/AllHeaders.md
```

|参数|含义|
|-|-|
|`all-header`|为所有使用了 `[StaticDataRecord]` 的记录生成表头的命令|
|`--record-path`|记录 `.cs` 文件所在的文件夹|
|`--output-file`|写入表头的 Markdown 文件。文件夹不存在时会创建|

表头生成工具同样在成功时返回 `0`，失败时返回 `1`。这一步只有需要的团队才设置。手写表头的团队和各自运行表头生成工具的团队不需要它。标准表头的规则和用法在[标准表头的生成与使用](../guide-common/standard-header.md)中说明。

## 配置示例

本节的配置只是一个例子，并不是 Sdp 强制要求的配置。存储库、分支和部署方式请按团队的情况决定。

这个例子的配置让数据人员和代码人员不必互相等待就能提交变更。这里假设团队的 Excel 和代码位于不同的存储库。

两个存储库各设两个分支。

|分支|含义|
|-|-|
|`latest`|数据人员和代码人员合并变更的分支。与另一个存储库尚未对上的变更也可以先合并|
|`stable`|指向最后一次部署成功的提交。不由人修改，由 CI 移动|

![生成管道配置示例。Excel 或代码的 latest 发生变化后，经过项目生成、标准表头生成、CSV 提取、加载检查、部署，提升到 stable。](./images/build-pipeline-flow.svg)

黄色方框是数据人员和代码人员做的事，蓝色方框是 CI 执行的步骤，紫色方框是存放产物的存储位置。

1. 用代码 `latest` 生成项目。只有 Excel 发生变化的运行也要生成，因为加载检查要用生成出的代码加载 CSV。
2. 如果记录有变化，就生成标准表头。提取失败时，把它随失败通知一起发送。这是只有需要的团队才设置的步骤。
3. 用 Excel `latest` 和记录 `latest` 提取 CSV，并上传到存储位置。
4. 下载上传的 CSV，做加载检查。
5. 部署通过检查的代码和 CSV。
6. 部署成功后，把代码和 Excel 的 `stable` 移到本次运行所用的提交。这称为提升。

任何一步失败，都停止管道并通知数据人员和代码人员。由于不提升，`stable` 不会变化。

合并到 `latest` 之前，不要求通过这些检查。即使只凭一方的变更会导致提取失败，也要能先合并，这样才不必等待另一方。

提升不会新生成或上传任何东西，只是让 `stable` 指向已有的提交。CSV 是由代码和 Excel 得出的产物，因此不提升。

提升的提交是管道启动时获取的提交。即使运行期间有新的变更合并到 `latest`，那些变更也留到下一次运行再检查。

变更最好拆小、频繁合并。变更小，失败时容易找到原因，可以马上修复。`latest` 一通过就会部署，其他人的变更也不用等太久。

### 需要一并配置的事项

创建管道时，请一并配置下面三项。

- 让管道一次只运行一个。两次运行同时进行时，先启动的运行可能后提升，使 `stable` 退回到之前的提交。
- 提取时把管道的运行编号传给 `--version`，为每次运行分出各自的 CSV 文件夹。把这个文件夹上传到存储位置，加载检查和部署只使用本次运行的文件夹。`--version` 在[按文件夹划分提取结果](#按文件夹划分提取结果)中说明。
- 标准表头只读取记录 `.cs` 文件来生成。所以记录是否有变化，要看本次运行带入的变更有没有修改记录文件夹中的文件。记录文件夹没变，标准表头也就没变，这一步可以跳过。

### 一方的变更先合并的情况

这是代码人员先在记录中添加列的情况。工作表中没有对应的表头，提取失败。数据人员对照标准表头在工作表中加上这一列后即可通过。

![代码人员先添加列的情况。1. 代码人员在记录中添加列并合并到代码 latest。CI 生成了标准表头，但工作表中没有表头，CSV 提取失败。2. CI 把新表头通知给数据人员。不提升，stable 保持不变。3. 数据人员在 Excel 中添加列并合并到 Excel latest。CI 中项目生成、提取、加载检查、部署全部成功。4. CI 把代码和 Excel 提升到 stable。](./images/merge-order-code-first.svg)

这是数据人员先在工作表中添加列的情况。提取工具不提取记录中没有的列，所以不会失败，照常部署。这时的 CSV 中没有新列。在记录中添加该列之后，从下一次部署的 CSV 开始才包含新列。

![数据人员先添加列的情况。1. 数据人员在 Excel 中添加列并合并到 Excel latest。记录中没有的列被忽略，CI 中项目生成、提取、加载检查、部署全部成功。2. CI 把代码和 Excel 提升到 stable。3. 代码人员在记录中添加列并合并到代码 latest。CI 中项目生成、标准表头生成、提取、加载检查、部署全部成功。4. CI 把代码和 Excel 提升到 stable。](./images/merge-order-data-first.svg)

这是数据人员先修改工作表列名的情况。记录查找的仍是旧名称，提取失败。代码人员修改记录后，两项变更一起部署。代码一方先修改时只是顺序相反，结果相同。

![数据人员先修改列名的情况。1. 数据人员修改 Excel 的列名并合并到 Excel latest。记录仍是旧名称，CI 中 CSV 提取失败。2. CI 通知代码人员需要修改记录。不提升，stable 保持不变。3. 代码人员修改记录的列名并合并到代码 latest。CI 中项目生成、标准表头生成、提取、加载检查、部署全部成功。4. CI 把代码和 Excel 提升到 stable。](./images/merge-order-rename.svg)

## 接下来阅读

- 提取工具和标准表头生成工具的所有选项在 [`ExcelColumnExtractor`](../reference/tools/ExcelColumnExtractor.md) 和 [`StaticDataHeaderGenerator`](../reference/tools/StaticDataHeaderGenerator.md) 中说明。
- 生成、提取、加载时所做检查的完整列表在[验证](../reference/validation.md)中说明。
- Unity 项目的配置在[在 Unity 中使用](./06-unity.md)中说明。

---

[目录](../README.md)

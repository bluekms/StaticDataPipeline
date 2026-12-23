<!-- source: Docs/ko/reference/installation.md @ 75723aeddc9e6c7ac600e9646bef102fda3b1b97 -->

# 安装

本文档说明在 [Releases 页面](https://github.com/bluekms/StaticDataPipeline/releases)下载的文件和安装方法。第一次接触的话，请先按[入门的第 1 步](../01-getting-started.md#1-安装)操作一遍。

## 各阶段所需的内容

[Sdp 的工作流程](../02-introduction.md#sdp-的工作流程)中，每个阶段要安装的东西不同。只需准备自己所在阶段的那一行。

|阶段|所需内容|
|-|-|
|**数据人员**|<ul><li>Excel</li><li>想在提交数据之前自行验证时，需要 `ExcelColumnExtractor` 可执行文件</li><li>想生成标准表头时，需要 `StaticDataHeaderGenerator` 可执行文件</li></ul>|
|**代码人员**|<ul><li>.NET 10 SDK</li><li>引用 `Sdp.dll`</li><li>作为分析器引用 `Sdp.SourceGenerator.dll`</li><li>想生成标准表头时，需要 `StaticDataHeaderGenerator` 可执行文件</li></ul>|
|**生成管道**|<ul><li>`ExcelColumnExtractor` 可执行文件</li><li>用于生成项目的 .NET SDK</li></ul>|
|**运行时**|<ul><li>`Sdp.dll`</li><li>生成好的项目程序集</li><li>提取出的 CSV 文件夹</li></ul>|

## 在 Releases 下载的文件

|文件|用途|
|-|-|
|`Sdp-v<版本>.zip`|库。里面有下面三个文件夹，只取需要的文件夹使用|
|`Sdp.Tools-v<版本>-win-x64.zip`|Windows 用的工具。里面有 `ExcelColumnExtractor.exe` 和 `StaticDataHeaderGenerator.exe`|
|`Sdp.Tools-v<版本>-linux-x64.zip`|Linux 用的工具。里面有 `ExcelColumnExtractor` 和 `StaticDataHeaderGenerator`|

`Sdp-v<版本>.zip` 中的文件夹如下。

|文件夹|用途|
|-|-|
|`net10.0`|在服务器和工具项目中引用。里面有 `Sdp.dll` 和存放语言资源的 `ko`、`ja`、`zh-Hans`、`zh-Hant` 文件夹|
|`netstandard2.1`|在 Unity 中引用。里面只有 `Sdp.dll`|
|`analyzers`|里面有源生成器 `Sdp.SourceGenerator.dll`。服务器和 Unity 使用同一个文件|

目前还没有分发 NuGet 包。

## 安装工具

解压工具 zip 会得到两个可执行文件。两个工具各自只有一个可执行文件。不安装 .NET 运行时也能运行，也没有必须放在一起的文件。放到任意文件夹，或者添加到 PATH 即可。

工具在首次运行时把可执行文件中附带的运行时解压到临时文件夹，之后就使用解压出来的运行时。临时文件夹在 Windows 上是 `%TEMP%\.net`，在 Linux 上是 `$HOME/.net`。如果所在环境无法写入该文件夹，请用 `DOTNET_BUNDLE_EXTRACT_BASE_DIR` 环境变量指定其他文件夹。

在 Linux 上，系统中必须有 ICU 库（libicu）。大多数发行版都自带，但 Docker 的最小镜像中可能没有。没有的话，工具会输出 `Couldn't find a valid ICU package installed on the system.` 这条消息并停止。这时请用发行版的包管理器安装。

```bash
apt-get install -y libicu74
```

包名中的数字因发行版的版本而异。Ubuntu 24.04 是 `libicu74`，Debian 12 是 `libicu72`。

### 工具输出消息的语言

两个工具按 OS 的显示语言输出消息。语言资源包含在可执行文件中，不需要另外下载。

|OS 的显示语言|消息|
|-|-|
|简体中文|简体中文|
|繁体中文|繁体中文|
|英语|英文|
|日语|日文|
|韩语|韩文|
|其他语言|英文|

以韩文为准。中文、英文、日文消息由 AI 翻译，可能有不自然的地方。敬请谅解。

`--help` 显示的选项说明也跟随显示语言。只有 `--help` 的前两行（工具名称和版本、Copyright）和默认值标注 `(Default: ...)` 不论什么语言都是英文。

在 Linux 上跟随 `LANG` 环境变量。`LANG=zh_CN.UTF-8` 时是中文，`LANG=en_US.UTF-8` 时是英文，`LANG=ja_JP.UTF-8` 时是日文，`LANG=ko_KR.UTF-8` 时是韩文。如果设置了 `LC_ALL` 或 `LC_MESSAGES`，则优先于 `LANG` 采用它们的值。

在 Windows 上想不受 OS 语言影响、固定为英文时，请设置 `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` 环境变量。它用于把 CI 日志固定为英文。这个变量固定的不只是消息，而是工具进程的整个区域性。

## 引用 Sdp

如果已经把 `Sdp-v<版本>.zip` 解压到项目的 `libs` 文件夹，请在项目文件中添加以下内容。

```xml
<ItemGroup>
  <Reference Include="Sdp">
    <HintPath>libs\net10.0\Sdp.dll</HintPath>
  </Reference>
  <Analyzer Include="libs\analyzers\Sdp.SourceGenerator.dll" />
  <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="9.0.7" />
</ItemGroup>
```

- `Sdp.SourceGenerator.dll` 在生成项目时生成 CSV 映射、表加载、外键验证和视图构建的代码。声明记录、表和 `StaticDataManager` 的项目必须**作为分析器**引用这个 dll。
- 用 `<Reference HintPath>` 引用时，不会一并引用 `Sdp.dll` 依赖的包。因此要自行添加 `Microsoft.Extensions.Logging.Abstractions`（9.0.7）。`netstandard2.1` 文件夹中的 `Sdp.dll` 是配合 Unity 用 `Microsoft.Extensions.Logging.Abstractions` 8.0.0 和 `System.Collections.Immutable` 8.0.0 生成的。使用这个 dll 时，还要添加 `System.Collections.Immutable`（8.0.0 及以上）。

### Sdp 输出错误消息的语言

Sdp 在加载时输出的错误消息也有简体中文、繁体中文、英文、日文和韩文。把 `net10.0` 文件夹保持解压后的原样，让 `ko`、`ja`、`zh-Hans`、`zh-Hant` 文件夹位于 `Sdp.dll` 旁边再引用，就会输出与 OS 显示语言相符的消息。只引用 `Sdp.dll` 时始终是英文。

在 Unity 中消息以英文输出。Unity 有时不会把语言文件夹中的资源 dll 包含到构建中，所以 `netstandard2.1` 文件夹里一个 `ko`、`ja`、`zh-Hans`、`zh-Hant` 文件夹都没有放。

添加到 Unity 的方法，以及在 Unity 2021 LTS 这样无法运行 Sdp 源生成器的环境中使用的方法，在[在 Unity 中使用](../guide-code/06-unity.md)中说明。生成的代码的种类和查看方法在[源生成器](./source-generator.md)中说明。

---

[目录](../README.md)

<!-- source: Docs/ko/reference/installation.md @ 75723aeddc9e6c7ac600e9646bef102fda3b1b97 -->

# Installation

This document explains the files that you download from the [Releases page](https://github.com/bluekms/StaticDataPipeline/releases) and how to install them. If you are new to Sdp, follow [step 1 of Getting started](../01-getting-started.md#1-install) first.

## What each stage needs

What you install is different for each stage of [How Sdp works](../02-introduction.md#how-sdp-works). Prepare only the row for your own stage.

|Stage|What you need|
|-|-|
|**Data author**|<ul><li>Excel</li><li>The `ExcelColumnExtractor` executable, to validate data yourself before you submit it</li><li>The `StaticDataHeaderGenerator` executable, to make standard headers</li></ul>|
|**Code author**|<ul><li>.NET 10 SDK</li><li>A reference to `Sdp.dll`</li><li>An analyzer reference to `Sdp.SourceGenerator.dll`</li><li>The `StaticDataHeaderGenerator` executable, to make standard headers</li></ul>|
|**Build pipeline**|<ul><li>The `ExcelColumnExtractor` executable</li><li>A .NET SDK to build the project</li></ul>|
|**Runtime**|<ul><li>`Sdp.dll`</li><li>The assembly of the built project</li><li>The folder of extracted CSV</li></ul>|

## Files that you download from Releases

|File|Purpose|
|-|-|
|`Sdp-v<version>.zip`|The library. It contains the three folders below, and you use only the folders that you need|
|`Sdp.Tools-v<version>-win-x64.zip`|The tools for Windows. It contains `ExcelColumnExtractor.exe` and `StaticDataHeaderGenerator.exe`|
|`Sdp.Tools-v<version>-linux-x64.zip`|The tools for Linux. It contains `ExcelColumnExtractor` and `StaticDataHeaderGenerator`|

The folders of `Sdp-v<version>.zip` are as follows.

|Folder|Purpose|
|-|-|
|`net10.0`|Server and tool projects reference this folder. It contains `Sdp.dll` and the `ko`, `ja`, `zh-Hans`, and `zh-Hant` folders, which hold the language resources|
|`netstandard2.1`|Unity references this folder. It contains only `Sdp.dll`|
|`analyzers`|It contains the source generator `Sdp.SourceGenerator.dll`. Servers and Unity use the same file|

The NuGet package is not distributed yet.

## Installing the tools

When you extract the tools zip, you get two executables. Each of the two tools is a single executable. It runs without an installed .NET runtime, and no other file has to be next to it. Put it in any folder that you like, or add it to PATH.

On its first run, a tool extracts the runtime inside the executable into a temporary folder and uses that copy from then on. The temporary folder is `%TEMP%\.net` on Windows and `$HOME/.net` on Linux. In an environment that cannot write to that folder, specify another folder with the `DOTNET_BUNDLE_EXTRACT_BASE_DIR` environment variable.

On Linux, the system must have the ICU library (libicu). Most distributions include it, but a minimal Docker image might not. Without it, the tool prints the message `Couldn't find a valid ICU package installed on the system.` and stops. In that case, install it with the package manager of the distribution.

```bash
apt-get install -y libicu74
```

The number in the package name is different for each distribution version. Ubuntu 24.04 uses `libicu74`, and Debian 12 uses `libicu72`.

### Language of the messages from the tools

The two tools print messages in the display language of the OS. The language resources are inside the executable, so there is nothing more to download.

|Display language of the OS|Messages|
|-|-|
|English|English|
|Chinese (Simplified)|Simplified Chinese|
|Chinese (Traditional)|Traditional Chinese|
|Japanese|Japanese|
|Korean|Korean|
|Any other language|English|

Korean is the source. The English, Chinese, and Japanese messages were translated by AI, so some of them may read awkwardly. Thank you for your understanding.

The option descriptions that `--help` shows also follow the display language. Only the first two lines of `--help` (the tool name and version, and the copyright) and the default value marker `(Default: ...)` are in English regardless of the language.

On Linux, the tools follow the `LANG` environment variable. `LANG=en_US.UTF-8` gives English, `LANG=zh_CN.UTF-8` gives Chinese, `LANG=ja_JP.UTF-8` gives Japanese, and `LANG=ko_KR.UTF-8` gives Korean. If you set `LC_ALL` or `LC_MESSAGES`, the tools follow that value before `LANG`.

To lock the messages to English on Windows regardless of the OS language, set the `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` environment variable. Use it to lock CI logs to English. This variable locks the whole culture of the tool process, not only the messages.

## Referencing Sdp

If you extracted `Sdp-v<version>.zip` into the `libs` folder of the project, add the following to the project file.

```xml
<ItemGroup>
  <Reference Include="Sdp">
    <HintPath>libs\net10.0\Sdp.dll</HintPath>
  </Reference>
  <Analyzer Include="libs\analyzers\Sdp.SourceGenerator.dll" />
  <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="9.0.7" />
</ItemGroup>
```

- `Sdp.SourceGenerator.dll` generates the code for CSV mapping, table loading, foreign key validation, and view building when you build the project. A project that declares records, tables, or a `StaticDataManager` must reference this dll **as an analyzer**.
- A reference through `<Reference HintPath>` does not bring in the packages that `Sdp.dll` depends on. So add `Microsoft.Extensions.Logging.Abstractions` (9.0.7) yourself. The `Sdp.dll` in the `netstandard2.1` folder is built for Unity against `Microsoft.Extensions.Logging.Abstractions` 8.0.0 and `System.Collections.Immutable` 8.0.0. When you use this dll, also add `System.Collections.Immutable` (8.0.0 or later).

### Language of the error messages from Sdp

The error messages that Sdp produces during a load are also available in English, Simplified Chinese, Traditional Chinese, Japanese, and Korean. Keep the `net10.0` folder as extracted, so that the `ko`, `ja`, `zh-Hans`, and `zh-Hant` folders are next to `Sdp.dll`, and reference it. Then the messages appear in the display language of the OS. If you reference only `Sdp.dll`, the messages are always in English.

In Unity, the messages are in English. Unity sometimes does not include the resource dlls of the language folders in a build, so the `netstandard2.1` folder contains none of the `ko`, `ja`, `zh-Hans`, and `zh-Hant` folders.

[Using Sdp in Unity](../guide-code/06-unity.md) explains how to add Sdp to Unity and how to use it in environments that cannot run the Sdp source generator, such as Unity 2021 LTS. [Source generator](./source-generator.md) explains the kinds of generated code and how to examine them.

---

[Contents](../README.md)

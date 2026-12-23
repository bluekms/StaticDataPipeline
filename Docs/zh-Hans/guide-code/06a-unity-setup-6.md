<!-- source: Docs/ko/guide-code/06a-unity-setup-6.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 在 Unity 6.0 及以上版本中添加 Sdp

本文档说明如何在 Unity 6.0 及以上版本的 Unity 项目中添加 `Sdp.dll` 和源生成器，对应[在 Unity 中使用](./06-unity.md)的第 1 步和第 2 步。如果版本低于 Unity 6.0，请按[在低于 Unity 6.0 的版本中添加 Sdp](./06b-unity-setup-before-6.md)操作。

## 1. 添加 Sdp.dll

从 [Releases 页面](https://github.com/bluekms/StaticDataPipeline/releases)下载 `Sdp-v<版本>.zip`，把其中 `netstandard2.1` 文件夹里的 `Sdp.dll` 放到 `Assets` 下的文件夹中。本文档放在 `Assets/Sdp/Plugins`。`net10.0` 文件夹里的 `Sdp.dll` 在 Unity 中不使用。

在 Unity 中，Sdp 的错误消息以英文显示。`netstandard2.1` 文件夹中不包含语言资源。

### 添加依赖 DLL

`Sdp.dll` 使用 `Microsoft.Extensions.Logging.Abstractions` 和 `System.Collections.Immutable` 两个包。请添加下面四个 DLL。

依赖 DLL 以 NuGet 包的形式分发。创建一个引用这两个包的项目并生成，就能连同这两个包所依赖的 DLL 一起取得。需要 .NET SDK。

1. 在 Unity 项目的 `Assets` 之外创建一个文件夹，放入内容如下的 `SdpDependencies.csproj`。

   ```xml
   <Project Sdk="Microsoft.NET.Sdk">

     <PropertyGroup>
       <TargetFramework>netstandard2.1</TargetFramework>
       <CopyLocalLockFileAssemblies>true</CopyLocalLockFileAssemblies>
       <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
     </PropertyGroup>

     <ItemGroup>
       <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="8.0.0" />
       <PackageReference Include="System.Collections.Immutable" Version="8.0.0" />
     </ItemGroup>

   </Project>
   ```

2. 在该文件夹中执行下面的命令。

   ```bash
   dotnet build SdpDependencies.csproj -c Release -o out
   ```

3. 从 `out` 文件夹的 DLL 中，把下面文件夹结构里的四个放到 `Sdp.dll` 所在的文件夹。其余的不添加。`System.Memory.dll` 这样的 DLL 已经包含在 Unity 中。

添加之后，文件夹如下。

```
Assets/Sdp/Plugins/
├── Sdp.dll
├── Microsoft.Extensions.Logging.Abstractions.dll
├── Microsoft.Extensions.DependencyInjection.Abstractions.dll
├── System.Collections.Immutable.dll
└── System.Runtime.CompilerServices.Unsafe.dll
```

- 项目文件中写的版本是 `Sdp.dll` 引用的版本。只在把 Sdp 换成新版本时才需要重新确认。
- 如果 Unity 项目中已有同名的 DLL，只保留版本较高的那一个。`System.Collections.Immutable` 必须是 8.0.0 及以上。
- 有些 Unity 编辑器版本已经包含这些 DLL。Unity 6.3 中没有，Unity 6.6 中有。在编辑器已包含这些 DLL 的版本中，无论是否添加都能编译。
- 在 Unity 6.3 中不添加这些 DLL，会出现找不到 `Microsoft.Extensions.Logging` 命名空间的编译错误。

## 2. 把源生成器作为分析器添加

让 Unity 把 `Sdp-v<版本>.zip` 的 `analyzers` 文件夹里的 `Sdp.SourceGenerator.dll` 识别为分析器。

1. 把 `Sdp.SourceGenerator.dll` 放到 `Assets` 下的文件夹中。
2. 在 Unity 编辑器中选中这个 DLL，在 Inspector 中取消所有平台的勾选，因为它不应进入构建出的游戏。不取消的话，Unity 会试图把这个 DLL 当作游戏代码读取，并报出 `Unable to resolve reference 'Microsoft.CodeAnalysis'` 错误。
3. 在同一个 Inspector 的 Asset Labels 中添加 `RoslynAnalyzer` 标签。

这样设置后，Unity 每次编译脚本时都会生成代码。记录、表和 `GameStaticData` 必须与这个 DLL 位于同一个程序集定义的范围内。声明有误时，Unity 控制台会显示以 `SDP` 开头的错误。各个错误的含义在[诊断代码](../reference/diagnostics.md)中说明。

## 接下来的操作

回到[在 Unity 中使用](./06-unity.md#3-按-c-9-编写声明)，从第 3 步继续。

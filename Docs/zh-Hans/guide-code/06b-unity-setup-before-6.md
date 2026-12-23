<!-- source: Docs/ko/guide-code/06b-unity-setup-before-6.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 在低于 Unity 6.0 的版本中添加 Sdp

本文档说明如何在低于 Unity 6.0 的 Unity 项目中添加 `Sdp.dll`，并在 Unity 之外生成代码，对应[在 Unity 中使用](./06-unity.md)的第 1 步和第 2 步。如果是 Unity 6.0 及以上版本，请按[在 Unity 6.0 及以上版本中添加 Sdp](./06a-unity-setup-6.md)操作。

## 1. 添加 Sdp.dll

从 [Releases 页面](https://github.com/bluekms/StaticDataPipeline/releases)下载 `Sdp-v<版本>.zip`，把其中 `netstandard2.1` 文件夹里的 `Sdp.dll` 放到 `Assets` 下的文件夹中。本文档放在 `Assets/Sdp/Plugins`。`net10.0` 文件夹里的 `Sdp.dll` 在 Unity 中不使用。

在 Unity 中，Sdp 的错误消息以英文显示。`netstandard2.1` 文件夹中不包含语言资源。

### 添加依赖 DLL

`Sdp.dll` 使用 `Microsoft.Extensions.Logging.Abstractions` 和 `System.Collections.Immutable` 两个包。在低于 Unity 6.0 的版本中，请添加下面四个 DLL。

依赖 DLL 以 NuGet 包的形式分发。创建一个引用这两个包的项目并生成，就能连同这两个包所依赖的 DLL 一起获取。需要 .NET SDK，第 2 步生成代码时也使用同一个 SDK。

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

2. 在该文件夹中运行下面的命令。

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

## 2. 在 Unity 之外生成代码

在 Unity 之外放一个 .NET 项目，在那里生成代码，再复制到 Unity 项目中。

![在 Unity 之外生成代码的流程。Generator 项目通过源链接引入 Assets/Sdp/StaticData 中的记录、表和 GameStaticData，用 dotnet build 生成项目，再把生成的 .g.cs 复制到 Assets/Sdp/Generated。](./images/unity-generate-flow.svg)

### 生成用项目

在 Unity 项目的 `Assets` 之外创建 `Generator` 文件夹，放入 `Generator.csproj`。在其中的 `libs` 文件夹里放入 `netstandard2.1` 文件夹的 `Sdp.dll` 和 `analyzers` 文件夹的 `Sdp.SourceGenerator.dll`。

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>disable</ImplicitUsings>
    <EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
  </PropertyGroup>

  <ItemGroup>
    <Compile Include="..\Assets\Sdp\StaticData\**\*.cs" />
  </ItemGroup>

  <ItemGroup>
    <Reference Include="Sdp">
      <HintPath>libs\Sdp.dll</HintPath>
    </Reference>
    <Analyzer Include="libs\Sdp.SourceGenerator.dll" />
    <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="8.0.0" />
  </ItemGroup>

</Project>
```

- 用 `<Compile Include>` 直接读取 Unity 一侧的源代码。声明只放在 Unity 项目这一处。
- `<LangVersion>9.0</LangVersion>` 让项目像 Unity 一样按 C# 9 编译。在这里能生成，在 Unity 中也就能编译。
- `<EmitCompilerGeneratedFiles>` 让生成的代码输出为文件。
- 这个项目不引用 `UnityEngine`。如果 `Assets/Sdp/StaticData` 的文件中用到了 `UnityEngine` 的类型，在这里就无法生成。

### 生成并复制代码

```bash
dotnet build Generator.csproj -c Release --no-incremental
```

生成的文件位于 `obj/Release/net10.0/generated/Sdp.SourceGenerator/Sdp.SourceGenerator.SdpIncrementalGenerator/`。把这个文件夹中的 `.cs` 文件全部复制到 `Assets/Sdp/Generated`。

- 生成项目之前，先删除上面的 `generated` 文件夹。即使删除了某个记录，它的文件也可能还留在这个文件夹里。
- 复制之前，先删除 `Assets/Sdp/Generated` 中原有的 `.cs` 文件。已删除记录的代码如果留着，Unity 中会出现编译错误。
- 每次修改记录、表或 `GameStaticData` 都必须重新生成。请把删除、生成项目、复制写进同一个脚本。

## 接下来的操作

回到[在 Unity 中使用](./06-unity.md#3-按-c-9-编写声明)，从第 3 步继续。

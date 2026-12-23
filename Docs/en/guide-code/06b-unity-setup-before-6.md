<!-- source: Docs/ko/guide-code/06b-unity-setup-before-6.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Adding Sdp to Unity versions before 6.0

This document explains how to add `Sdp.dll` to a Unity project on a version before Unity 6.0 and generate code outside Unity. It covers steps 1 and 2 of [Using Sdp in Unity](./06-unity.md). For Unity 6.0 or later, follow [Adding Sdp to Unity 6.0 or later](./06a-unity-setup-6.md).

## 1. Adding Sdp.dll

Get `Sdp-v<version>.zip` from the [Releases page](https://github.com/bluekms/StaticDataPipeline/releases). Put the `Sdp.dll` from its `netstandard2.1` folder in a folder under `Assets`. This document uses `Assets/Sdp/Plugins`. Unity does not use the `Sdp.dll` in the `net10.0` folder.

In Unity, the error messages of Sdp are in English. The `netstandard2.1` folder does not include language resources.

### Adding the dependency DLLs

`Sdp.dll` uses two packages, `Microsoft.Extensions.Logging.Abstractions` and `System.Collections.Immutable`. On versions before Unity 6.0, add the four DLLs below.

The dependency DLLs are distributed as NuGet packages. If you create a project that references the two packages and build it, you also get the DLLs that the two packages depend on. You need the .NET SDK, and you use the same SDK to generate code in step 2.

1. Create a folder outside `Assets` of the Unity project, and put a `SdpDependencies.csproj` with the following content in it.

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

2. Run the following command in that folder.

   ```bash
   dotnet build SdpDependencies.csproj -c Release -o out
   ```

3. From the DLLs in the `out` folder, put the four that are in the folder tree below in the same folder as `Sdp.dll`. Do not add the rest. Unity already includes DLLs such as `System.Memory.dll`.

After you add them, the folder looks like this.

```
Assets/Sdp/Plugins/
├── Sdp.dll
├── Microsoft.Extensions.Logging.Abstractions.dll
├── Microsoft.Extensions.DependencyInjection.Abstractions.dll
├── System.Collections.Immutable.dll
└── System.Runtime.CompilerServices.Unsafe.dll
```

- The versions in the project file are the versions that `Sdp.dll` references. Check them again only when you change Sdp to a new version.
- If the Unity project already has a DLL with the same name, keep only the one with the higher version. `System.Collections.Immutable` must be 8.0.0 or later.

## 2. Generating code outside Unity

Keep a .NET project outside Unity, generate the code there, and copy it into the Unity project.

![Flow of generating code outside Unity. The Generator project takes in the records, tables, and GameStaticData in Assets/Sdp/StaticData as source links, builds them with dotnet build, and copies the generated .g.cs files to Assets/Sdp/Generated.](./images/unity-generate-flow.svg)

### The project for generation

Create a `Generator` folder outside `Assets` of the Unity project and put `Generator.csproj` in it. In the `libs` folder inside it, put the `Sdp.dll` from the `netstandard2.1` folder and the `Sdp.SourceGenerator.dll` from the `analyzers` folder.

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

- `<Compile Include>` reads the source on the Unity side as is. Keep the declarations in one place only, the Unity project.
- `<LangVersion>9.0</LangVersion>` makes the project compile as C# 9, like Unity. If it builds here, it also compiles in Unity.
- `<EmitCompilerGeneratedFiles>` writes the generated code out to files.
- This project does not reference `UnityEngine`. If a file in `Assets/Sdp/StaticData` uses a `UnityEngine` type, the project does not build here.

### Generating and copying the code

```bash
dotnet build Generator.csproj -c Release --no-incremental
```

The generated files are created in `obj/Release/net10.0/generated/Sdp.SourceGenerator/Sdp.SourceGenerator.SdpIncrementalGenerator/`. Copy all the `.cs` files in this folder to `Assets/Sdp/Generated`.

- Before you build, delete the `generated` folder above. Even after you delete a record, the file for that record can remain in this folder.
- Before you copy, delete the existing `.cs` files in `Assets/Sdp/Generated`. If code for a deleted record remains, Unity reports a compile error.
- You must generate again each time you change a record, a table, or `GameStaticData`. Put the delete, build, and copy steps in one script.

## What to do next

Go back to [Using Sdp in Unity](./06-unity.md#3-declaring-for-c-9) and continue from step 3.

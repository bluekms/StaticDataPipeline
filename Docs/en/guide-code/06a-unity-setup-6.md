<!-- source: Docs/ko/guide-code/06a-unity-setup-6.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Adding Sdp to Unity 6.0 or later

This document explains how to add `Sdp.dll` and the source generator to a Unity project on Unity 6.0 or later. It covers steps 1 and 2 of [Using Sdp in Unity](./06-unity.md). For versions before Unity 6.0, follow [Adding Sdp to Unity versions before 6.0](./06b-unity-setup-before-6.md).

## 1. Adding Sdp.dll

Get `Sdp-v<version>.zip` from the [Releases page](https://github.com/bluekms/StaticDataPipeline/releases). Put the `Sdp.dll` from its `netstandard2.1` folder in a folder under `Assets`. This document uses `Assets/Sdp/Plugins`. Unity does not use the `Sdp.dll` in the `net10.0` folder.

In Unity, the error messages of Sdp are in English. The `netstandard2.1` folder does not include language resources.

### Adding the dependency DLLs

`Sdp.dll` uses two packages, `Microsoft.Extensions.Logging.Abstractions` and `System.Collections.Immutable`. Add the four DLLs below.

The dependency DLLs are distributed as NuGet packages. If you create a project that references the two packages and build it, you also get the DLLs that the two packages depend on. You need the .NET SDK.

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
- Some Unity Editor versions already include these DLLs. Unity 6.3 does not, and Unity 6.6 does. In a version whose Editor includes the DLLs, the project compiles whether or not you add them.
- In Unity 6.3, if you do not add the DLLs, you get a compile error that says the `Microsoft.Extensions.Logging` namespace cannot be found.

## 2. Adding the source generator as an analyzer

Make Unity recognize `Sdp.SourceGenerator.dll`, which is in the `analyzers` folder of `Sdp-v<version>.zip`, as an analyzer.

1. Put `Sdp.SourceGenerator.dll` in a folder under `Assets`.
2. In the Unity Editor, select this DLL and clear every platform selection in the Inspector, because the DLL must not go into the built game. If you do not clear them, Unity tries to read this DLL as game code and reports the error `Unable to resolve reference 'Microsoft.CodeAnalysis'`.
3. In Asset Labels of the same Inspector, add the `RoslynAnalyzer` label.

With this setup, code is generated each time Unity compiles scripts. Records, tables, and `GameStaticData` must be in the scope of the same assembly definition as this DLL. If a declaration is wrong, an error that starts with `SDP` appears in the Unity console. [Diagnostic codes](../reference/diagnostics.md) explains what each error means.

## What to do next

Go back to [Using Sdp in Unity](./06-unity.md#3-declaring-for-c-9) and continue from step 3.

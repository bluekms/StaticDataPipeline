<!-- source: Docs/ko/guide-code/06b-unity-setup-before-6.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 在 Unity 6.0 之前的版本加入 Sdp

本文件說明如何在 Unity 6.0 之前的 Unity 專案中加入 `Sdp.dll`，並在 Unity 外部產生程式碼，對應[在 Unity 中使用](./06-unity.md)的步驟 1 與步驟 2。如果是 Unity 6.0 以上的版本，請依照[在 Unity 6.0 以上的版本加入 Sdp](./06a-unity-setup-6.md)。

## 1. 加入 Sdp.dll

從 [Releases 頁面](https://github.com/bluekms/StaticDataPipeline/releases)下載 `Sdp-v<版本>.zip`，把其中 `netstandard2.1` 資料夾的 `Sdp.dll` 放到 `Assets` 下的資料夾。本文件放在 `Assets/Sdp/Plugins`。`net10.0` 資料夾的 `Sdp.dll` 不在 Unity 中使用。

在 Unity 中，Sdp 的錯誤訊息以英文顯示。`netstandard2.1` 資料夾不含語言資源。

### 加入相依 DLL

`Sdp.dll` 使用 `Microsoft.Extensions.Logging.Abstractions` 與 `System.Collections.Immutable` 兩個套件。在 Unity 6.0 之前的版本中，請加入下列四個 dll。

相依 DLL 以 NuGet 套件散發。建立一個參考這兩個套件的專案並建置，就會連同這兩個套件所相依的 dll 一起取得。需要 .NET SDK，步驟 2 產生程式碼時也使用同一個 SDK。

1. 在 Unity 專案的 `Assets` 之外建立一個資料夾，放入內容如下的 `SdpDependencies.csproj`。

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

2. 在該資料夾中執行下列命令。

   ```bash
   dotnet build SdpDependencies.csproj -c Release -o out
   ```

3. 從 `out` 資料夾的 dll 中，把下方資料夾結構所列的四個放到與 `Sdp.dll` 相同的資料夾。其餘的不要加入。`System.Memory.dll` 這類 dll 已經內建在 Unity 中。

加入之後，資料夾如下。

```
Assets/Sdp/Plugins/
├── Sdp.dll
├── Microsoft.Extensions.Logging.Abstractions.dll
├── Microsoft.Extensions.DependencyInjection.Abstractions.dll
├── System.Collections.Immutable.dll
└── System.Runtime.CompilerServices.Unsafe.dll
```

- 專案檔中所寫的版本是 `Sdp.dll` 所參考的版本。只有在把 Sdp 換成新版本時才需要重新確認。
- Unity 專案中如果已有同名的 dll，只保留版本較高的那一個。`System.Collections.Immutable` 必須是 8.0.0 以上。

## 2. 在 Unity 外部產生程式碼

在 Unity 之外放一個 .NET 專案，在那裡產生程式碼，再複製到 Unity 專案。

![在 Unity 外部產生程式碼的流程。Generator 專案以原始碼連結引入 Assets/Sdp/StaticData 的記錄、資料表與 GameStaticData，以 dotnet build 建置，再把產生的 .g.cs 複製到 Assets/Sdp/Generated。](./images/unity-generate-flow.svg)

### 產生用專案

在 Unity 專案的 `Assets` 之外建立 `Generator` 資料夾，放入 `Generator.csproj`。其中的 `libs` 資料夾放入 `netstandard2.1` 資料夾的 `Sdp.dll` 與 `analyzers` 資料夾的 `Sdp.SourceGenerator.dll`。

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

- `<Compile Include>` 直接讀取 Unity 這一側的原始碼。宣告只放在 Unity 專案這一處。
- `<LangVersion>9.0</LangVersion>` 讓專案和 Unity 一樣以 C# 9 編譯。在這裡能建置，在 Unity 中也能編譯。
- `<EmitCompilerGeneratedFiles>` 讓產生的程式碼輸出成檔案。
- 這個專案不參考 `UnityEngine`。`Assets/Sdp/StaticData` 的檔案如果使用 `UnityEngine` 的型別，在這裡就無法建置。

### 程式碼產生與複製

```bash
dotnet build Generator.csproj -c Release --no-incremental
```

產生的檔案會建立在 `obj/Release/net10.0/generated/Sdp.SourceGenerator/Sdp.SourceGenerator.SdpIncrementalGenerator/`。把這個資料夾的 `.cs` 檔案全部複製到 `Assets/Sdp/Generated`。

- 建置之前先刪除上述的 `generated` 資料夾。即使刪除了記錄，該記錄的檔案仍可能留在這個資料夾中。
- 複製之前先刪除 `Assets/Sdp/Generated` 中原有的 `.cs` 檔案。已刪除記錄的程式碼如果留著，在 Unity 中會發生編譯錯誤。
- 每次修改記錄、資料表與 `GameStaticData` 都必須重新產生。請把刪除、建置、複製整合成一個指令碼。

## 接下來的操作

請回到[在 Unity 中使用](./06-unity.md#3-配合-c-9-宣告)，從步驟 3 繼續。

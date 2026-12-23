<!-- source: Docs/ko/guide-code/06a-unity-setup-6.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 在 Unity 6.0 以上的版本加入 Sdp

本文件說明如何在 Unity 6.0 以上的 Unity 專案中加入 `Sdp.dll` 與原始碼產生器，對應[在 Unity 中使用](./06-unity.md)的步驟 1 與步驟 2。如果是 Unity 6.0 之前的版本，請依照[在 Unity 6.0 之前的版本加入 Sdp](./06b-unity-setup-before-6.md)。

## 1. 加入 Sdp.dll

從 [Releases 頁面](https://github.com/bluekms/StaticDataPipeline/releases)下載 `Sdp-v<版本>.zip`，把其中 `netstandard2.1` 資料夾的 `Sdp.dll` 放到 `Assets` 下的資料夾。本文件放在 `Assets/Sdp/Plugins`。`net10.0` 資料夾的 `Sdp.dll` 不在 Unity 中使用。

在 Unity 中，Sdp 的錯誤訊息以英文顯示。`netstandard2.1` 資料夾不含語言資源。

### 加入相依 DLL

`Sdp.dll` 使用 `Microsoft.Extensions.Logging.Abstractions` 與 `System.Collections.Immutable` 兩個套件。請加入下列四個 dll。

相依 DLL 以 NuGet 套件散發。建立一個參考這兩個套件的專案並建置，就會連同這兩個套件所相依的 dll 一起取得。需要 .NET SDK。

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
- 有些 Unity 編輯器版本已經內建這些 dll。Unity 6.3 沒有，Unity 6.6 有。在編輯器內建這些 dll 的版本中，無論是否加入都能編譯。
- 在 Unity 6.3 中不加入這些 dll，會發生找不到 `Microsoft.Extensions.Logging` 命名空間的編譯錯誤。

## 2. 將原始碼產生器加入為分析器

讓 Unity 把 `Sdp-v<版本>.zip` 的 `analyzers` 資料夾中的 `Sdp.SourceGenerator.dll` 辨識為分析器。

1. 把 `Sdp.SourceGenerator.dll` 放到 `Assets` 下的資料夾。
2. 在 Unity 編輯器中選取這個 dll，並在 Inspector 中取消勾選所有平台，因為這個 dll 不應該包含在建置出的遊戲中。如果沒有取消，Unity 會嘗試把這個 dll 當成遊戲程式碼讀取，並發生 `Unable to resolve reference 'Microsoft.CodeAnalysis'` 錯誤。
3. 在同一個 Inspector 的 Asset Labels 中新增 `RoslynAnalyzer` 標籤。

這樣設定之後，Unity 每次編譯指令碼時都會產生程式碼。記錄、資料表與 `GameStaticData` 必須放在與這個 dll 相同的組件定義範圍內。宣告有誤時，Unity 主控台會顯示 `SDP` 開頭的錯誤。各個錯誤的意義在[診斷代碼](../reference/diagnostics.md)中說明。

## 接下來的操作

請回到[在 Unity 中使用](./06-unity.md#3-配合-c-9-宣告)，從步驟 3 繼續。

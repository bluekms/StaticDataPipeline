<!-- source: Docs/ko/guide-code/06b-unity-setup-before-6.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Unity 6.0 未満への Sdp の追加

Unity 6.0 未満の Unity プロジェクトに `Sdp.dll` を追加し、Unity の外でコードを生成する方法を説明します。[Unity での使用](./06-unity.md)の手順 1 と手順 2 に当たります。Unity 6.0 以降の場合は、[Unity 6.0 以降への Sdp の追加](./06a-unity-setup-6.md)に従います。

## 1. Sdp.dll の追加

[Releases ページ](https://github.com/bluekms/StaticDataPipeline/releases)でダウンロードした `Sdp-v<バージョン>.zip` の `netstandard2.1` フォルダーにある `Sdp.dll` を、`Assets` の下のフォルダーに置きます。このドキュメントでは `Assets/Sdp/Plugins` に置いています。`net10.0` フォルダーの `Sdp.dll` は Unity では使いません。

Unity では、Sdp のエラー メッセージは英語で表示されます。`netstandard2.1` フォルダーには言語リソースが含まれていません。

### 依存 DLL の追加

`Sdp.dll` は、`Microsoft.Extensions.Logging.Abstractions` と `System.Collections.Immutable` の 2 つのパッケージを使います。Unity 6.0 未満では、下に示す 4 つの DLL を追加します。

依存 DLL は NuGet パッケージとして配布されています。2 つのパッケージを参照するプロジェクトを 1 つ作ってビルドすると、2 つのパッケージが依存する DLL も一緒に取得できます。.NET SDK が必要で、手順 2 でコードを生成するときにも同じ SDK を使います。

1. Unity プロジェクトの `Assets` の外にフォルダーを 1 つ作り、次の内容の `SdpDependencies.csproj` を置きます。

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

2. そのフォルダーで次のコマンドを実行します。

   ```bash
   dotnet build SdpDependencies.csproj -c Release -o out
   ```

3. `out` フォルダーの DLL のうち、下のフォルダー構成にある 4 つを `Sdp.dll` と同じフォルダーに置きます。残りは追加しません。`System.Memory.dll` などの DLL は Unity にすでに含まれています。

追加すると、フォルダーは次のようになります。

```
Assets/Sdp/Plugins/
├── Sdp.dll
├── Microsoft.Extensions.Logging.Abstractions.dll
├── Microsoft.Extensions.DependencyInjection.Abstractions.dll
├── System.Collections.Immutable.dll
└── System.Runtime.CompilerServices.Unsafe.dll
```

- プロジェクト ファイルに書いたバージョンは、`Sdp.dll` が参照するバージョンです。Sdp を新しいバージョンに変えるときだけ確認し直します。
- Unity プロジェクトに同じ名前の DLL がすでにある場合は、バージョンが高いほうを 1 つだけ残します。`System.Collections.Immutable` は 8.0.0 以降でなければなりません。

## 2. Unity の外でのコード生成

Unity の外に .NET プロジェクトを 1 つ用意し、そこでコードを生成して Unity プロジェクトにコピーします。

![Unity の外でコードを生成する流れ。Assets/Sdp/StaticData のレコード、テーブル、GameStaticData を Generator プロジェクトがソース リンクで取り込み、dotnet build でビルドして、生成された .g.cs を Assets/Sdp/Generated にコピーします。](./images/unity-generate-flow.svg)

### 生成用プロジェクト

Unity プロジェクトの `Assets` の外に `Generator` フォルダーを作り、`Generator.csproj` を置きます。その中の `libs` フォルダーには、`netstandard2.1` フォルダーの `Sdp.dll` と `analyzers` フォルダーの `Sdp.SourceGenerator.dll` を置きます。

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

- `<Compile Include>` で Unity 側のソースをそのまま読み取ります。宣言は Unity プロジェクトの 1 か所にだけ置きます。
- `<LangVersion>9.0</LangVersion>` は、Unity と同じように C# 9 でコンパイルさせます。ここでビルドできれば、Unity でもコンパイルできます。
- `<EmitCompilerGeneratedFiles>` は、生成されたコードをファイルに出力させます。
- このプロジェクトは `UnityEngine` を参照しません。`Assets/Sdp/StaticData` のファイルで `UnityEngine` の型を使うと、ここではビルドできません。

### コードの生成とコピー

```bash
dotnet build Generator.csproj -c Release --no-incremental
```

生成されたファイルは `obj/Release/net10.0/generated/Sdp.SourceGenerator/Sdp.SourceGenerator.SdpIncrementalGenerator/` に作られます。このフォルダーの `.cs` ファイルをすべて `Assets/Sdp/Generated` にコピーします。

- ビルドする前に、上の `generated` フォルダーを削除します。レコードを削除しても、そのレコードのファイルがこのフォルダーに残っていることがあります。
- コピーする前に、`Assets/Sdp/Generated` の既存の `.cs` ファイルを削除します。削除したレコードのコードが残っていると、Unity でコンパイル エラーになります。
- レコード、テーブル、`GameStaticData` を変更するたびに、生成し直す必要があります。削除、ビルド、コピーを 1 つのスクリプトにまとめておきます。

## 次に行うこと

[Unity での使用](./06-unity.md#3-c-9-に合わせた宣言)に戻り、手順 3 から続けます。

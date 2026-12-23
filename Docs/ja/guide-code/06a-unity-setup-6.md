<!-- source: Docs/ko/guide-code/06a-unity-setup-6.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Unity 6.0 以降への Sdp の追加

Unity 6.0 以降の Unity プロジェクトに `Sdp.dll` とソース ジェネレーターを追加する方法を説明します。[Unity での使用](./06-unity.md)の手順 1 と手順 2 に当たります。Unity 6.0 未満の場合は、[Unity 6.0 未満への Sdp の追加](./06b-unity-setup-before-6.md)に従います。

## 1. Sdp.dll の追加

[Releases ページ](https://github.com/bluekms/StaticDataPipeline/releases)でダウンロードした `Sdp-v<バージョン>.zip` の `netstandard2.1` フォルダーにある `Sdp.dll` を、`Assets` の下のフォルダーに置きます。このドキュメントでは `Assets/Sdp/Plugins` に置いています。`net10.0` フォルダーの `Sdp.dll` は Unity では使いません。

Unity では、Sdp のエラー メッセージは英語で表示されます。`netstandard2.1` フォルダーには言語リソースが含まれていません。

### 依存 DLL の追加

`Sdp.dll` は、`Microsoft.Extensions.Logging.Abstractions` と `System.Collections.Immutable` の 2 つのパッケージを使います。下に示す 4 つの DLL を追加します。

依存 DLL は NuGet パッケージとして配布されています。2 つのパッケージを参照するプロジェクトを 1 つ作ってビルドすると、2 つのパッケージが依存する DLL も一緒に取得できます。.NET SDK が必要です。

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
- これらの DLL がすでに含まれている Unity エディターのバージョンもあります。Unity 6.3 には含まれておらず、Unity 6.6 には含まれています。エディターに DLL が含まれているバージョンでは、追加してもしなくてもコンパイルできます。
- Unity 6.3 で DLL を追加しないと、`Microsoft.Extensions.Logging` 名前空間が見つからないというコンパイル エラーになります。

## 2. ソース ジェネレーターをアナライザーとして追加

`Sdp-v<バージョン>.zip` の `analyzers` フォルダーにある `Sdp.SourceGenerator.dll` を、Unity がアナライザーとして認識するようにします。

1. `Sdp.SourceGenerator.dll` を `Assets` の下のフォルダーに置きます。
2. Unity エディターでこの DLL を選択し、Inspector のプラットフォームの選択をすべて解除します。ビルドしたゲームに含まれてはならないためです。解除しないと、Unity がこの DLL をゲームのコードとして読み込もうとして `Unable to resolve reference 'Microsoft.CodeAnalysis'` エラーを出します。
3. 同じ Inspector の Asset Labels に `RoslynAnalyzer` ラベルを追加します。

このようにしておくと、Unity がスクリプトをコンパイルするたびにコードが生成されます。レコード、テーブル、`GameStaticData` は、この DLL と同じアセンブリ定義の範囲に置く必要があります。宣言に誤りがあると、Unity のコンソールに `SDP` で始まるエラーが表示されます。各エラーの意味は[診断コード](../reference/diagnostics.md)で説明します。

## 次に行うこと

[Unity での使用](./06-unity.md#3-c-9-に合わせた宣言)に戻り、手順 3 から続けます。

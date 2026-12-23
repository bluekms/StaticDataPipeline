<!-- source: Docs/ko/reference/installation.md @ 75723aeddc9e6c7ac600e9646bef102fda3b1b97 -->

# インストール

このドキュメントでは、[Releases ページ](https://github.com/bluekms/StaticDataPipeline/releases)からダウンロードするファイルと、インストールの方法を説明します。初めての方は、まず[クイック スタートの手順 1](../01-getting-started.md#1-インストール)を試してみてください。

## 段階ごとに必要なもの

[Sdp の動作の流れ](../02-introduction.md#sdp-の動作の流れ)の段階ごとに、インストールするものが異なります。自分の段階に該当する行だけを準備すれば十分です。

|段階|必要なもの|
|-|-|
|**データ担当者**|<ul><li>Excel</li><li>データを提出する前に自分で検証する場合は、`ExcelColumnExtractor` の実行ファイル</li><li>標準ヘッダーを作る場合は、`StaticDataHeaderGenerator` の実行ファイル</li></ul>|
|**コード担当者**|<ul><li>.NET 10 SDK</li><li>`Sdp.dll` の参照</li><li>`Sdp.SourceGenerator.dll` のアナライザー参照</li><li>標準ヘッダーを作る場合は、`StaticDataHeaderGenerator` の実行ファイル</li></ul>|
|**ビルド パイプライン**|<ul><li>`ExcelColumnExtractor` の実行ファイル</li><li>プロジェクトをビルドする .NET SDK</li></ul>|
|**ランタイム**|<ul><li>`Sdp.dll`</li><li>ビルドしたプロジェクトのアセンブリ</li><li>抽出した CSV のフォルダー</li></ul>|

## Releases からダウンロードするファイル

|ファイル|用途|
|-|-|
|`Sdp-v<バージョン>.zip`|ライブラリです。下の 3 つのフォルダーが入っており、必要なフォルダーだけを選んで使います|
|`Sdp.Tools-v<バージョン>-win-x64.zip`|Windows 用のツールです。`ExcelColumnExtractor.exe` と `StaticDataHeaderGenerator.exe` が入っています|
|`Sdp.Tools-v<バージョン>-linux-x64.zip`|Linux 用のツールです。`ExcelColumnExtractor` と `StaticDataHeaderGenerator` が入っています|

`Sdp-v<バージョン>.zip` のフォルダーは次のとおりです。

|フォルダー|用途|
|-|-|
|`net10.0`|サーバーとツールのプロジェクトから参照します。`Sdp.dll` と、言語リソースが入った `ko`、`ja`、`zh-Hans`、`zh-Hant` フォルダーが入っています|
|`netstandard2.1`|Unity から参照します。`Sdp.dll` だけが入っています|
|`analyzers`|ソース ジェネレーター `Sdp.SourceGenerator.dll` が入っています。サーバーと Unity で同じファイルを使います|

NuGet パッケージはまだ配布していません。

## ツールのインストール

ツールの zip を展開すると、2 つの実行ファイルが出てきます。2 つのツールはそれぞれ 1 つの実行ファイルだけでできています。.NET ランタイムをインストールしなくても実行でき、一緒に置く必要のあるファイルもありません。好きなフォルダーに置くか、PATH に追加してください。

ツールは最初の実行時に実行ファイル内のランタイムを一時フォルダーに展開し、次回からはそれを使います。一時フォルダーは Windows では `%TEMP%\.net`、Linux では `$HOME/.net` です。そのフォルダーに書き込めない環境では、`DOTNET_BUNDLE_EXTRACT_BASE_DIR` 環境変数で別のフォルダーを指定します。

Linux ではシステムに ICU ライブラリ (libicu) が必要です。ほとんどのディストリビューションには入っていますが、Docker の最小イメージにはないことがあります。ない場合、ツールは `Couldn't find a valid ICU package installed on the system.` というメッセージを出力して停止します。その場合はディストリビューションのパッケージ マネージャーでインストールします。

```bash
apt-get install -y libicu74
```

パッケージ名の数字はディストリビューションのバージョンによって異なります。Ubuntu 24.04 では `libicu74`、Debian 12 では `libicu72` です。

### ツールが出力するメッセージの言語

2 つのツールは OS の表示言語に合わせてメッセージを出力します。言語リソースは実行ファイルに含まれているので、別途ダウンロードするものはありません。

|OS の表示言語|メッセージ|
|-|-|
|日本語|日本語|
|英語|英語|
|中国語 (簡体字)|中国語 (簡体字)|
|中国語 (繁体字)|中国語 (繁体字)|
|韓国語|韓国語|
|その他の言語|英語|

韓国語が基準です。日本語、英語、中国語のメッセージは AI が翻訳したものなので、不自然な箇所があるかもしれません。ご了承ください。

`--help` が表示するオプションの説明も、表示言語に従います。`--help` の最初の 2 行 (ツール名とバージョン、Copyright) と、既定値の表示 `(Default: ...)` だけは、言語に関係なく英語です。

Linux では `LANG` 環境変数に従います。`LANG=ja_JP.UTF-8` なら日本語、`LANG=en_US.UTF-8` なら英語、`LANG=zh_CN.UTF-8` なら中国語、`LANG=ko_KR.UTF-8` なら韓国語です。`LC_ALL` や `LC_MESSAGES` を設定している場合は、その値が `LANG` よりも優先されます。

Windows で OS の言語に関係なく英語に固定するには、`DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` 環境変数を設定します。CI のログを英語に固定するときに使います。この変数はメッセージだけでなく、ツールのプロセスのカルチャ全体を固定します。

## Sdp の参照

`Sdp-v<バージョン>.zip` をプロジェクトの `libs` フォルダーに展開した場合は、プロジェクト ファイルに次の内容を追加します。

```xml
<ItemGroup>
  <Reference Include="Sdp">
    <HintPath>libs\net10.0\Sdp.dll</HintPath>
  </Reference>
  <Analyzer Include="libs\analyzers\Sdp.SourceGenerator.dll" />
  <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="9.0.7" />
</ItemGroup>
```

- `Sdp.SourceGenerator.dll` は、プロジェクトをビルドするときに、CSV のマッピング、テーブルのロード、外部キーの検証、ビューのビルドを行うコードを生成します。レコード、テーブル、`StaticDataManager` を宣言するプロジェクトは、この dll を**アナライザーとして**参照する必要があります。
- `<Reference HintPath>` で参照すると、`Sdp.dll` が依存するパッケージは一緒に参照されません。そのため、`Microsoft.Extensions.Logging.Abstractions` (9.0.7) を直接追加します。`netstandard2.1` フォルダーの `Sdp.dll` は、Unity に合わせて `Microsoft.Extensions.Logging.Abstractions` 8.0.0 と `System.Collections.Immutable` 8.0.0 でビルドされています。この dll を使うときは、`System.Collections.Immutable` (8.0.0 以上) も追加します。

### Sdp が出力するエラー メッセージの言語

Sdp がロード時に出力するエラー メッセージにも、日本語、英語、中国語 (簡体字、繁体字)、韓国語があります。`net10.0` フォルダーを展開したままにして、`Sdp.dll` の隣に `ko`、`ja`、`zh-Hans`、`zh-Hant` フォルダーがある状態で参照すると、OS の表示言語に合ったメッセージが出力されます。`Sdp.dll` だけを参照した場合は常に英語です。

Unity ではメッセージが英語で出力されます。Unity は言語フォルダーのリソース dll をビルドに含めないことがあるため、`netstandard2.1` フォルダーには `ko`、`ja`、`zh-Hans`、`zh-Hant` フォルダーを 1 つも入れていません。

Unity に追加する方法と、Unity 2021 LTS のように Sdp のソース ジェネレーターを実行できない環境で使う方法は、[Unity での使用](../guide-code/06-unity.md)で説明します。生成されるコードの種類と確認方法は、[ソース ジェネレーター](./source-generator.md)で説明します。

---

[目次](../README.md)

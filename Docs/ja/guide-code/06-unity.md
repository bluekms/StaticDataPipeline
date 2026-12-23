<!-- source: Docs/ko/guide-code/06-unity.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Unity での使用

Unity プロジェクトに Sdp を追加し、CSV をロードする方法を説明します。レコード、テーブル、`GameStaticData` を宣言する方法はサーバーと同じなので、[クイック スタート](../01-getting-started.md)を先に終えてから読むことをお勧めします。

Sdp は、プロジェクトのビルド時にソース ジェネレーターが生成したコードで CSV を読み取ります。実行時にリフレクションで型を調べないので、IL2CPP ビルドやコード ストリッピングでもそのまま動作します。`link.xml` は必要ありません。

次の Unity バージョンで、ロードと検索ができることを確認しています。

|Unity|確認した構成|
|-|-|
|Unity 2021.3|IL2CPP、Managed Stripping Level High のビルド|
|Unity 6.3|エディターと Mono ビルド|

## 作業の順序

手順 1 と手順 2 は、Unity のバージョンによってドキュメントが分かれています。使っているバージョンのドキュメントに沿って進めたあと、このドキュメントの手順 3 に戻ります。

![Unity のバージョンごとの作業の順序。Unity 6.0 以降は、Sdp.dll と依存 DLL の追加、ソース ジェネレーターをアナライザーとして追加の順で、Unity 6.0 未満は、Sdp.dll と依存 DLL の追加、Unity の外でのコード生成の順です。そのあとの C# 9 に合わせた宣言と CSV のロードは同じです。](./images/unity-setup-flow.svg)

|Unity|手順 1 と手順 2 を説明するドキュメント|
|-|-|
|Unity 6.0 以降|[Unity 6.0 以降への Sdp の追加](./06a-unity-setup-6.md)|
|Unity 6.0 未満|[Unity 6.0 未満への Sdp の追加](./06b-unity-setup-before-6.md)|

Sdp のソース ジェネレーターは、Roslyn 4.3 以降のコンパイラで実行されます。Unity では Unity 6.0 (バージョン番号 6000.0) が Roslyn 4.3 を使う最初のバージョンなので、手順 2 がバージョンによって変わります。Unity マニュアルの [Create and use a source generator](https://docs.unity3d.com/Manual/create-source-generator.html) でバージョンを選んで確認できます。

## 3. C# 9 に合わせた宣言

Unity 2021.3 と Unity 6.3 のコンパイラは C# 9 までをサポートし、ランタイムは .NET Standard 2.1 です。ソース ジェネレーターを追加する方法に関係なく、それより後に登場した構文と型は次のように書き換えます。

|使用できないもの|Unity では|
|-|-|
|クラスのプライマリ コンストラクター `class GameStaticData(ILogger logger)`|コンストラクターを書きません。ロガーを渡すときは、[ログの確認](#ログの確認)のように通常のコンストラクターを書きます|
|本体のないクラス `class ItemTable : StaticDataTable<ItemRecord>;`|空の中かっこを書いたクラス|
|ファイル スコープの名前空間 `namespace MyGame;`|中かっこで囲んだ名前空間|
|パラメーターの Attribute の中で同じレコードのパラメーターを指す `nameof(Kind)`|文字列 `"Kind"`。Unity 2021.3 で確認した制約です|
|`DateOnly`、`TimeOnly`|`DateTime`。前の 2 つの型は .NET Standard 2.1 にありません|

```csharp
public partial class ItemTable : StaticDataTable<ItemRecord>
{
}

public partial class GameStaticData : StaticDataManager<GameStaticData.TableSet>
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

レコードをコンパイルするには `IsExternalInit` 型が必要ですが、Unity 2021.3 と Unity 6.3 にはありません。次のファイルを Unity プロジェクトに 1 つ置きます。

```csharp
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit
    {
    }
}
```

## 4. CSV のロード

抽出した CSV は `Assets/StreamingAssets` の下に置きます。プラットフォームに応じて、2 つの方法で読み取ります。

|方法|使える場所|
|-|-|
|`LoadAsync(フォルダーのパス)`|CSV がファイルとして存在するプラットフォーム。Sdp が `File` で読み取ります|
|`LoadAsync(読み取りデリゲート)`|すべてのプラットフォーム。Android の StreamingAssets は APK の中にあり、`File` では読み取れないので、この方法を使います。サーバーからダウンロードする CSV もこの方法で読み取ります|

### フォルダーのパスによるロード

```csharp
var staticData = new GameStaticData();
await staticData.LoadAsync(Path.Combine(Application.streamingAssetsPath, "Csv"));
```

### 読み取りデリゲートによるロード

読み取りデリゲートは、CSV ファイルの名前を受け取り、その内容を返す関数です。ファイル名は `GameItems.Items.csv` のような `{ファイル}.{シート}.csv` の形です。

```csharp
var staticData = new GameStaticData();
await staticData.LoadAsync(fileName => DownloadTextAsync(csvRootUrl + "/" + Uri.EscapeDataString(fileName)));
```

`csvRootUrl` は CSV があるアドレス、`DownloadTextAsync` はアドレスの内容を文字列で返すプロジェクトの関数です。`UnityWebRequest` で作ります。

- Sdp は、読み取りデリゲートを CSV ファイルごとに 1 回呼び出します。同じ CSV を読み取るテーブルが複数あっても 1 回です。
- 読み取りデリゲートはすべて、`LoadAsync` を呼び出したスレッドで呼び出されます。`Start` で呼び出した場合はメイン スレッドなので、`UnityWebRequest` を使えます。
- 読み取りデリゲートがスローした例外は、`LoadAsync` がスローする `AggregateException` にそのまま格納されます。Sdp はファイル名を付け加えないので、読み取りデリゲートで例外にアドレスを含めてスローします。
- `GameStaticData` は 1 回だけ作成し、static フィールドや DI コンテナーに保持して使い続けます。

## メイン スレッドとロード

Sdp は、読み取りデリゲートが返した `Task` を待ってから、CSV の解析と検証を続けて行います。`UnityWebRequest` で読み取る読み取りデリゲートを渡して `Start` でロードしたときに、それぞれの処理がどのスレッドで実行されるかを、Unity 2021.3 のエディターと IL2CPP ビルドで確認しました。

|処理内容|実行されるスレッド|
|-|-|
|読み取りデリゲートの呼び出し|メイン スレッド|
|CSV の解析と検証|スレッド プールの複数のスレッド。テーブルどうしは並列でロードされます|
|`await staticData.LoadAsync(...)` のあとのコード|メイン スレッド|

ロード中もメイン スレッドは止まりません。ロードが終わったあとには、Unity オブジェクトを操作するコードを続けて書いてかまいません。

最初のロードが終わるまでは、`Current` は `null` です。`LoadAsync` を `await` したあとで検索します。

## ログの確認

Sdp は、ロードにかかった時間を `Microsoft.Extensions.Logging.ILogger` に記録します。テーブルごとにかかった時間を確認するには、ロガーを渡します。

まず、`GameStaticData` に `ILogger` を受け取るコンストラクターを書きます。

```csharp
public partial class GameStaticData : StaticDataManager<GameStaticData.TableSet>
{
    public GameStaticData(ILogger logger)
        : base(logger)
    {
    }

    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

`using UnityEngine;` があるファイルでは、`ILogger` が `UnityEngine.ILogger` と衝突してコンパイル エラーになります。そのようなファイルでは、`Microsoft.Extensions.Logging.ILogger` と省略せずに書きます。

Unity には、`Microsoft.Extensions.Logging.ILogger` を実装したクラスがありません。プロジェクトで使っているログ ライブラリのロガーを渡すか、自分で実装します。実装する方法は、Microsoft のドキュメントの[カスタム ロガーを作成する](https://learn.microsoft.com/ja-jp/dotnet/core/extensions/logging/custom-provider#create-the-custom-logger)で説明されています。

レベルごとに記録される内容は[ロードと検索](./03-load.md#ログ)で説明します。

## 次に読むもの

- `LoadAsync` と `Current`、再ロードする方法は[ロードと検索](./03-load.md)で説明します。
- 抽出とロード検査を自動で実行する方法は[ビルド パイプラインの構成方法](./05-build-pipeline.md)で説明します。
- 生成されるコードの種類と確認する方法は[ソース ジェネレーター](../reference/source-generator.md)で説明します。
- Releases でダウンロードするファイルは[インストール](../reference/installation.md)で説明します。

---

[目次](../README.md)

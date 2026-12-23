<!-- source: Docs/ko/01-getting-started.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# クイック スタート

このドキュメントの手順に沿って進めると、Excel の 3 つのシートのデータを C# のランタイムでロードして検索できるようになります。インストールは手順 1 で説明するので、ほかのドキュメントを先に読む必要はありません。

最後まで進めると、次のものができあがります。

- 3 つのシートがある Excel ファイル `GameItems.xlsx`
- シートごとに 1 つずつ宣言したレコードとテーブル
- 3 つのテーブルを 1 回の `LoadAsync` で同時にロードする `GameStaticData`
- ロードしたテーブルからキーで行を検索して出力するプログラム

Sdp の要点だけを扱います。外部キーやビューなどの機能は、[次に読むもの](#次に読むもの)のドキュメントで説明します。

## 人が行う作業

Sdp を使うときに人が直接作るものは、Excel ファイルと C# の宣言の 2 つだけです。**データ担当者**は Excel にデータを入力し、**コード担当者**は C# でレコードを宣言します。Excel ファイル名、シート名、列名さえ合意すれば、データ担当者とコード担当者は互いを待たずに作業できます。

![Sdp を使う順序。コード担当者が手順 1 ~ 3 でインストールと宣言を行い、手順 4 でプロジェクトをビルドします。データ担当者は手順 5 でシートを作成します。ビルド パイプラインの手順 6 の CSV の抽出はレコードと Excel を受け取って CSV を作り、ランタイムの手順 7 のロードと検索は CSV とアセンブリを受け取ります。](./images/getting-started-flow.svg)

黄色は人が直接作る手順で、青は Sdp が処理する手順です。

手順 2 ~ 4 と手順 5 は同時に進めてもかまいません。データ担当者とコード担当者が作ったものは手順 6 で 1 つになります。抽出ツールがレコードと Excel の両方を読み取るためです。

## 1. インストール

.NET 10 SDK が必要です。

[Releases ページ](https://github.com/bluekms/StaticDataPipeline/releases)から 2 つのファイルをダウンロードします。

- `Sdp-v<バージョン>.zip`
- `Sdp.Tools-v<バージョン>-win-x64.zip` (Linux では `Sdp.Tools-v<バージョン>-linux-x64.zip`)

コンソール プロジェクトを 1 つ作成します。

```bash
dotnet new console -o MyGame
```

`Sdp-v<バージョン>.zip` は `MyGame/libs` フォルダーに展開します。ツールの zip に入っている抽出ツール `ExcelColumnExtractor.exe` は `MyGame` フォルダーに置きます。抽出ツールは手順 6 で使います。

`MyGame/MyGame.csproj` に次の内容を追加します。

```xml
<ItemGroup>
  <Reference Include="Sdp">
    <HintPath>libs\net10.0\Sdp.dll</HintPath>
  </Reference>
  <Analyzer Include="libs\analyzers\Sdp.SourceGenerator.dll" />
  <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="9.0.7" />
</ItemGroup>
```

- `Sdp.dll` は Attribute と `StaticDataTable`、`StaticDataManager` を定義したライブラリです。
- `Sdp.SourceGenerator.dll` は、プロジェクトをビルドするときに CSV を読み取るコードを生成します。実行時に使うライブラリではないので、`<Analyzer>` で指定して**アナライザーとして**参照します。
- `Microsoft.Extensions.Logging.Abstractions` は `Sdp.dll` が使うパッケージです。dll を直接参照した場合は一緒に参照されないので、別途追加します。

このドキュメントで作るフォルダーは次のとおりです。

```
MyGame/
├── MyGame.csproj
├── ExcelColumnExtractor.exe
├── libs/               Sdp-v<バージョン>.zip を展開したフォルダー
│   ├── net10.0/
│   │   └── Sdp.dll
│   └── analyzers/
│       └── Sdp.SourceGenerator.dll
├── Program.cs          手順 7
├── GameStaticData.cs   手順 3
├── Records/            手順 2
│   └── GameRecords.cs
├── Excels/             手順 5
│   └── GameItems.xlsx
└── csv/                手順 6 で作成される
```

Releases のほかのファイルと、ツールが出力するメッセージの言語は、[インストール](./reference/installation.md)で説明します。Unity プロジェクトの場合は、このドキュメントを終えたあとに [Unity での使用](./guide-code/06-unity.md)を続けて読んでください。

## 2. レコードの宣言

`Records/GameRecords.cs` を作成します。

```csharp
using Sdp.Attributes;

public enum ItemCategory
{
    Consumable,
    Weapon,
    Armor,
}

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    [Range(0, 1_000_000)] int Price,
    ItemCategory Category);

[StaticDataRecord("GameItems", "Heroes")]
public sealed partial record HeroRecord(
    int Id,
    string Name,
    int Level);

[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    [RegularExpression(@"^.{1,50}$")] string Title,
    int RewardItemId);
```

- **`[StaticDataRecord("ファイル", "シート")]`** の 1 番目の引数は拡張子を除いた Excel ファイル名で、2 番目の引数はシート名です。`ItemRecord` は `GameItems.xlsx` の `Items` シートを読み取り、抽出した CSV は `GameItems.Items.csv` になります。
- **パラメーター名がそのままシートのヘッダー名**です。
- **`partial`** は必ず指定します。自分で宣言した型に、ソース ジェネレーターがコードを追加するためです。レコード、テーブル、TableSet、`StaticDataManager` を継承した型は、すべて `partial` で宣言します。
- **`sealed`** はレコードに必ず指定します。`sealed` のレコードは値を比較するときに仮想呼び出しを経由しないため、パフォーマンスの面で有利です。指定し忘れると、プロジェクトのビルドがエラーで停止します。テーブルと `StaticDataManager` を継承した型には指定しなくてもかまいません。
- **`[Key]`** は `Id` の値が行ごとに異なるかを検査します。`[Key]` を適用したパラメーターはこのレコードを検索するキーになり、ソース ジェネレーターがキーで検索する `Get`、`TryGet` をテーブルに生成します。
- **`[Range(0, 1_000_000)]`** は `Price` の値が 0 から 1,000,000 までの範囲にあるかを検査します。
- **`[RegularExpression(@"^.{1,50}$")]`** は `Title` の値が正規表現に一致するかを検査します。ここでは 1 ~ 50 文字です。

3 つの Attribute の検査は、手順 6 で CSV を抽出するときと、手順 7 でロードするときの両方で実行されます。そのため、データ担当者はデータを提出する前に、自分の PC で抽出ツールを実行して値を確認できます。

## 3. テーブルと StaticDataManager の宣言

`GameStaticData.cs` を作成します。テーブルは `StaticDataTable<レコード>` を継承し、`GameStaticData` は `StaticDataManager<TableSet>` を継承します。

```csharp
using Microsoft.Extensions.Logging;
using Sdp.Manager;
using Sdp.Table;

public partial class ItemTable : StaticDataTable<ItemRecord>;

public partial class HeroTable : StaticDataTable<HeroRecord>;

public partial class QuestTable : StaticDataTable<QuestRecord>;

public partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

- テーブルの本体は空にしておきます。これだけの宣言で、テーブルの `Records` からシートのすべてのレコードを読み取れます。`Records` は CSV に入力された行の順序を保ちます。
- `ItemRecord` には `[Key]` があるので、ソース ジェネレーターが `ItemTable` に `Get(int key)` と `TryGet` を生成します。`[Key]` がない `HeroTable`、`QuestTable` には生成しません。キー以外の列で検索する必要がある場合は、テーブルにインデックスを自分で定義します。方法は[レコードとテーブルの追加](./guide-code/01-record-and-table.md)で説明します。
- `GameStaticData` がロードするテーブルは、**TableSet** レコードのパラメーターとして記述します。シートが追加されたら、TableSet のパラメーター リストに 1 行追加します。
- レコード、テーブル、TableSet、`GameStaticData` は同じプロジェクトに置く必要があります。

## 4. プロジェクトのビルド

ここまで進めたら、プロジェクトをビルドします。

```bash
dotnet build
```

Excel や CSV がなくても進められます。

ビルドが `SDP` で始まるエラーで停止した場合は、宣言に不備があります。最も多いのは `partial` の指定漏れです。各エラーの意味と修正方法は[診断コード](./reference/diagnostics.md)で説明します。

## 5. シートの作成

`Excels/GameItems.xlsx` を作成し、`Items`、`Heroes`、`Quests` の 3 つのシートを用意します。各シートには `A1` からヘッダーを 1 行書き、その下にデータを入力します。ヘッダーには手順 2 で書いたパラメーター名をそのまま使います。

`Items` シート:

|       | **A** | **B**  | **C** | **D**      |
|-------|-------|--------|-------|------------|
| **1** | Id    | Name   | Price | Category   |
| **2** | 1     | Potion | 100   | Consumable |
| **3** | 2     | Sword  | 5000  | Weapon     |
| **4** | 3     | Shield | 4000  | Armor      |

`Heroes` シート:

|       | **A** | **B**  | **C** |
|-------|-------|--------|-------|
| **1** | Id    | Name   | Level |
| **2** | 1     | Knight | 10    |
| **3** | 2     | Archer | 8     |

`Quests` シート:

|       | **A** | **B**         | **C**        |
|-------|-------|---------------|--------------|
| **1** | Id    | Title         | RewardItemId |
| **2** | 1     | First Steps   | 1            |
| **3** | 2     | Forge a Sword | 2            |

- `Category` には enum のメンバー名を書きます。大文字と小文字を区別します。
- メモのように、レコードにない列をシートに追加してもかまいません。抽出ツールはレコードに必要な列だけを抽出します。
- この例はヘッダーが短く、レコードのスキーマも単純なので、手で書いてもかまいません。スキーマが複雑なレコードのヘッダーは、[標準ヘッダー生成ツール](./guide-common/standard-header.md)で作ってシートに貼り付けます。

## 6. CSV の抽出

手順 1 でダウンロードした抽出ツールを `MyGame` フォルダーで実行します。

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv
```

|引数|意味|
|-|-|
|`--record-path`|レコードの `.cs` ファイルがあるフォルダー|
|`--excel-path`|Excel ファイルがあるフォルダー|
|`--output-path`|CSV を書き込むフォルダー|

Linux では実行ファイル名だけを `ExcelColumnExtractor` に変えます。

抽出ツールは `csv` フォルダーに、シートごとに CSV を 1 つずつ作成します。ファイル名は `{ファイル}.{シート}.csv` の形式です。

```
csv/
├── GameItems.Items.csv
├── GameItems.Heroes.csv
└── GameItems.Quests.csv
```

`GameItems.Items.csv`:

```
Id,Name,Price,Category
1,Potion,100,Consumable
2,Sword,5000,Weapon
3,Shield,4000,Armor
```

抽出ツールは CSV を作成しながら、レコードが要求するヘッダーがシートにあるか、セルの値が型に合っているか、`[Range]` と `[RegularExpression]` を満たしているか、enum の名前が正しいかをあわせて検査します。1 つでも合わないものがあれば、どのシートのどの列かをログに記録したうえで、0 以外の終了コードを返します。

`Items` シートの `Price` の 1 つを `2000000` に変えて、もう一度実行してみてください。`[Range(0, 1_000_000)]` の範囲を外れるので、抽出が失敗します。確認できたら値を元に戻します。

## 7. ロードと検索

`Program.cs` を次の内容に書き換えます。

```csharp
using Microsoft.Extensions.Logging.Abstractions;

var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
await staticData.LoadAsync("./csv");

var tables = staticData.Current;

var sword = tables.ItemTable.Get(2);
Console.WriteLine($"{sword.Name}: {sword.Price}");

foreach (var quest in tables.QuestTable.Records)
{
    Console.WriteLine($"{quest.Id} {quest.Title}");
}
```

```bash
dotnet run
```

```
Sword: 5000
1 First Steps
2 Forge a Sword
```

- `LoadAsync` に CSV フォルダーのパスを渡すと、TableSet のすべてのテーブルをロードして検証します。
- `LoadAsync` をもう一度呼び出すと、新しいデータをロードします。ロードと検証が終わるまでは既存のテーブルを引き続き検索でき、終わると `Current` を新しいデータにアトミックに置き換えます。
- テーブルの呼び出しは必ず `Current` の 1 か所を経由してください。テーブルを別に保持して使うと、`LoadAsync` をもう一度呼び出したあとに古いデータと新しいデータが混ざることがあります。詳しくは[ロードと検索](./guide-code/03-load.md)で説明します。
- 実行時に必要なのはビルドしたアセンブリと `csv` フォルダーだけです。Excel と抽出ツールは必要ありません。

シートが追加されたら、レコード 1 つ、テーブル 1 つ、TableSet のパラメーター 1 つを追加し、手順 2 から手順 7 までを繰り返します。

## 次に読むもの

|内容|ドキュメント|
|-|-|
|シートを作成する方法|[シートの作成](./guide-data/01-sheet.md)|
|データを提出する前に確認する方法|[抽出によるデータの確認](./guide-data/02-extract.md)|
|スキーマが複雑なレコードのヘッダーの書き方|[標準ヘッダーの生成と使用](./guide-common/standard-header.md)|
|キー以外の列で検索する方法|[レコードとテーブルの追加](./guide-code/01-record-and-table.md)|
|ほかのシートの値を参照する列の検証|[テーブル間の参照の検証](./guide-code/02-foreign-keys.md)|
|サーバーでデータを再ロードする方法|[ロードと検索](./guide-code/03-load.md)|
|CI で抽出を実行する方法|[ビルド パイプラインの構成方法](./guide-code/05-build-pipeline.md)|
|Unity で使う方法|[Unity での使用](./guide-code/06-unity.md)|
|Sdp の利点と動作の流れ|[概要](./02-introduction.md)|

---

[目次](./README.md)

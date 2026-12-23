<!-- source: Docs/ko/README.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Sdp 日本語ドキュメント

Excel データを C# のレコード宣言で検証し、不変のデータ構造にロードしてメモリ上で高速に検索するライブラリ **StaticDataPipeline (Sdp)** の日本語ドキュメントです。

このドキュメントは[韓国語ドキュメント](../ko/README.md)を AI が翻訳したものです。内容が異なる場合は韓国語ドキュメントの内容を優先してください。ご了承ください。

- [**データ担当者とコード担当者は互いを待ちません**](./02-introduction.md#データ担当者とコード担当者は互いを待ちません)。ファイル、シート、列の名前を合意すれば、データ担当者は Excel だけを、コード担当者は C# の宣言だけを修正します。
- [**エラーがあれば最も早い時点で知らせます**](./02-introduction.md#エラーがあれば最も早い時点で知らせます)。プロジェクトをビルドするとき、CSV を抽出するとき、データをロードするときに検査します。
- [**データ仕様をレコード宣言で管理します**](./02-introduction.md#データ仕様をレコード宣言で管理します)。型、列、外部キーの関係を C# のレコードと Attribute で表現すれば、ロードと検証を行うコードはソース ジェネレーターが生成します。
- [**ロードしたデータは変わりません**](./02-introduction.md#ロードしたデータは変わりません)。レコードもコレクションもすべて不変です。
- [**Unity でも動作します**](./02-introduction.md#20-での変更点)。リフレクションを使わずにロードするので、IL2CPP ビルドでもそのまま使えます。

ゲームのサーバーとクライアント、シミュレーション ツールのように、一度ロードしたあとは読み取るだけのデータに適しています。

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    [Range(0, 1_000_000)] int Price);

public partial class ItemTable : StaticDataTable<ItemRecord>;
```

```csharp
await staticData.LoadAsync("./csv");

var sword = staticData.Current.ItemTable.Get(2);
Console.WriteLine($"{sword.Name}: {sword.Price}");
```

CSV を読み取るコードと、宣言にない `Get` は、プロジェクトをビルドするときに生成されます。`staticData` の宣言方法まで含めた完全な例は[クイック スタート](./01-getting-started.md)にあります。

初めての方は[**クイック スタート**](./01-getting-started.md)から試してみてください。インストールから検索までを 1 ページで扱います。Sdp がどのように生産性を高め、どの段階で動作するかは[概要](./02-introduction.md)で説明します。

人が直接行う作業は Excel の作成と C# の宣言の 2 つだけで、残りはビルド パイプラインで自動的に実行できます。この流れを 1 枚にまとめた図が[概要](./02-introduction.md#sdp-の動作の流れ)にあります。

## 目次

### 1. [クイック スタート](./01-getting-started.md)

インストール、宣言、抽出、ロード、検索を、簡単な例に沿って試せます。

### 2. [概要](./02-introduction.md)

主な利点、2.0 での変更点、Sdp の動作の流れ。

### 3. データ担当者向けガイド

- [シートの作成](./guide-data/01-sheet.md)
- [抽出によるデータの確認](./guide-data/02-extract.md)
- [標準ヘッダーの生成と使用](./guide-common/standard-header.md)

### 4. コード担当者向けガイド

データ構造を合意したあとは、データ担当者とコード担当者が互いを待たずに同時に作業を進められます。

- [レコードとテーブルの追加](./guide-code/01-record-and-table.md)
- [テーブル間の参照の検証](./guide-code/02-foreign-keys.md)
- [ロードと検索](./guide-code/03-load.md)
- [ビューの定義](./guide-code/04-views.md)
- [ビルド パイプラインの構成方法](./guide-code/05-build-pipeline.md)
- [Unity での使用](./guide-code/06-unity.md)
- [DI コンテナーへの登録](./guide-code/07-dependency-injection.md)

あわせて読むドキュメント: [標準ヘッダーの生成と使用](./guide-common/standard-header.md)

### 5. リファレンス

使い方を短い例とともに確認できます。

- **Attribute**: [`[ColumnName]`](./reference/attributes/ColumnName.md), [`[DateTimeFormat]`](./reference/attributes/DateTimeFormat.md), [`[ForeignKey]`](./reference/attributes/ForeignKey.md), [`[Ignore]`](./reference/attributes/Ignore.md), [`[Interval]`](./reference/attributes/Interval.md), [`[Key]`](./reference/attributes/Key.md), [`[Length]`](./reference/attributes/Length.md), [`[NoKeyIndex]`](./reference/attributes/NoKeyIndex.md), [`[NullString]`](./reference/attributes/NullString.md), [`[Range]`](./reference/attributes/Range.md), [`[RegularExpression]`](./reference/attributes/RegularExpression.md), [`[SingleColumnCollection]`](./reference/attributes/SingleColumnCollection.md), [`[StaticDataRecord]`](./reference/attributes/StaticDataRecord.md), [`[SwitchForeignKey]`](./reference/attributes/SwitchForeignKey.md), [`[TimeSpanFormat]`](./reference/attributes/TimeSpanFormat.md), [2 つの列を比較する Attribute](./reference/attributes/comparison.md)
- **クラス**: [`StaticDataTable`](./reference/classes/StaticDataTable.md), [`UniqueIndex`](./reference/classes/UniqueIndex.md), [`MultiIndex`](./reference/classes/MultiIndex.md), [`StaticDataManager`](./reference/classes/StaticDataManager.md), [`StaticDataView`](./reference/classes/StaticDataView.md)
- **サポートされる型**: [単一値](./reference/types/single-values.md), [厳密に型指定されたラッパーと enum キー](./reference/types/strongly-typed-wrappers.md), [コレクション](./reference/types/collections.md), [ネストされたレコード](./reference/types/nested-records.md)
- **ツール**: [`ExcelColumnExtractor`](./reference/tools/ExcelColumnExtractor.md), [`StaticDataHeaderGenerator`](./reference/tools/StaticDataHeaderGenerator.md)
- [インストール](./reference/installation.md)
- [検証](./reference/validation.md)
- [ソース ジェネレーター](./reference/source-generator.md)
- [診断コード](./reference/diagnostics.md)

### 6. 役割別の読む順序

[クイック スタート](./01-getting-started.md)を一度最後まで試したあと、必要になったときに該当するドキュメントを探して読むことをお勧めします。最初から順に読む場合は、役割に応じた次の順序が適しています。

- **データ担当者**
  1. [概要](./02-introduction.md)
  2. [シートの作成](./guide-data/01-sheet.md)
  3. [抽出によるデータの確認](./guide-data/02-extract.md)
  4. [標準ヘッダーの生成と使用](./guide-common/standard-header.md)
- **コード担当者**
  1. [概要](./02-introduction.md)
  2. [クイック スタート](./01-getting-started.md)
  3. [レコードとテーブルの追加](./guide-code/01-record-and-table.md)から[ビューの定義](./guide-code/04-views.md)まで
  4. スキーマが複雑なレコードの場合は[標準ヘッダーの生成と使用](./guide-common/standard-header.md)
  5. プロジェクトのビルドが `SDPxxxx` エラーで停止した場合は[診断コード](./reference/diagnostics.md)
- **ビルド パイプライン担当**
  1. [ビルド パイプラインの構成方法](./guide-code/05-build-pipeline.md)
  2. [`ExcelColumnExtractor`](./reference/tools/ExcelColumnExtractor.md), [`StaticDataHeaderGenerator`](./reference/tools/StaticDataHeaderGenerator.md)
  3. [検証](./reference/validation.md)
  4. Unity プロジェクトの場合は [Unity での使用](./guide-code/06-unity.md)
- **ランタイム統合担当**
  1. [ロードと検索](./guide-code/03-load.md)
  2. [ビューの定義](./guide-code/04-views.md)
  3. DI コンテナーを使う場合は [DI コンテナーへの登録](./guide-code/07-dependency-injection.md)
  4. [`StaticDataManager`](./reference/classes/StaticDataManager.md)

### 7. [ライセンス](./reference/license.md)

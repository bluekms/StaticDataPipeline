<!-- source: Docs/ko/guide-code/01-record-and-table.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# レコードとテーブルの追加

シート 1 つをプログラムで使うには、レコード 1 つとテーブル 1 つを宣言します。このドキュメントでは、[クイック スタート](../01-getting-started.md)の `GameItems` の例を引き続き使い、宣言の方法とテーブルから行を検索する方法を説明します。

|宣言|役割|
|-|-|
|レコード|シートの 1 行がどの列で構成されるかを決めます。列の値が守るべき条件もあわせて書きます|
|テーブル|ロードしたレコードをすべて保持し、行を検索する方法を提供します。インデックスと検証を自分で追加できます|
|TableSet|`StaticDataManager` がロードするテーブルの一覧です|

## レコードの宣言

レコードは `[StaticDataRecord]` を適用した `sealed partial record` として宣言します。パラメーター 1 つがシートの列 1 つに対応します。

```csharp
using Sdp.Attributes;

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    int Price);
```

- 1 番目の引数は拡張子を除いた Excel ファイル名で、2 番目の引数はシート名です。抽出した CSV の名前は `GameItems.Items.csv` になります。
- パラメーター名がシートのヘッダー名です。大文字と小文字まで一致している必要があります。
- シートにはレコードにない列がほかにあってもかまいません。抽出ツールはレコードにある列だけを抽出します。
- `partial` は必ず指定します。ソース ジェネレーターが、CSV を読み取るコードをこのレコードに追加します。
- `sealed` も必ず指定します。`sealed` のない record では、2 つの値を比較するたびに仮想呼び出しが発生します。

### シートごとにヘッダーの開始セルが異なる場合

ヘッダーの開始セルは、抽出ツールを実行するときに `--start-cell` で指定します。一部のシートだけ別のセルから始まる場合は、そのレコードの 3 番目の引数にセルのアドレスを書きます。

```csharp
[StaticDataRecord("GameItems", "Heroes", "B3")]
public sealed partial record HeroRecord(
    [Key] int Id,
    string Name,
    int Level);
```

3 番目の引数を書いたレコードは、`--start-cell` に関係なくそのセルから読み取ります。

## 列への条件の指定

パラメーターの型と Attribute で、列の値が守るべき条件を決めます。条件は、CSV を抽出するときとデータをロードするときの両方で検査します。

```csharp
public enum ItemCategory
{
    Consumable,
    Weapon,
    Armor,
}

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    [ColumnName("ItemName")] string Name,
    [Range(0, 1_000_000)] int Price,
    ItemCategory Category,
    [NullString("-")] string? Description);
```

このレコードが読み取る `Items` シートは次のとおりです。[クイック スタート](../01-getting-started.md)のシートの `Name` ヘッダーを `ItemName` に変え、`Description` 列と `Memo` 列を追加しました。

|       | **A** | **B**    | **C** | **D**      | **E**       | **F**        |
|-------|-------|----------|-------|------------|-------------|--------------|
| **1** | Id    | ItemName | Price | Category   | Description | Memo         |
| **2** | 1     | Potion   | 100   | Consumable | Heals 50 HP | 序盤の報酬   |
| **3** | 2     | Sword    | 5000  | Weapon     | -           |              |
| **4** | 3     | Shield   | 4000  | Armor      | -           | バランス確認 |

`Memo` はレコードにない列です。シートに置いても抽出されません。

|宣言|意味|
|-|-|
|`[ColumnName("ItemName")]`|シートのヘッダー名がパラメーター名と異なるときに書きます。この列のヘッダーは `ItemName` です|
|`[Range(0, 1_000_000)]`|値は 0 から 1,000,000 の範囲でなければなりません|
|`ItemCategory Category`|enum 型の場合は、セルにメンバー名を書きます。大文字と小文字を区別します|
|`[NullString("-")] string?`|値がない場合がある列です。セルに `-` を書くと `null` として読み取ります|

- 値がない場合がある列は、型を nullable で宣言し、必ず `[NullString]` もあわせて適用します。抜けていると、プロジェクトのビルドがエラーで停止します。
- nullable でない列には `[NullString]` を適用できません。
- 値がないことを示す目印に何を使うかは、データ担当者と一緒に決めます。[シートの作成](../guide-data/01-sheet.md)でデータ担当者に案内している内容に合わせます。

このほかの Attribute は、[目次のリファレンス](../README.md#5-リファレンス)で 1 つずつ説明します。1 つの列に複数の値を入れる方法と、レコードの中にレコードを置く方法は、[コレクション](../reference/types/collections.md)と[ネストされたレコード](../reference/types/nested-records.md)で説明します。スキーマが複雑なレコードのヘッダーは、[標準ヘッダーの生成と使用](../guide-common/standard-header.md)に従って作ります。

## テーブルの宣言

テーブルは `StaticDataTable<レコード>` を継承した `partial class` として宣言します。機能を追加しないなら 1 行で済みます。

```csharp
using Sdp.Table;

public partial class ItemTable : StaticDataTable<ItemRecord>;

public partial class HeroTable : StaticDataTable<HeroRecord>;
```

宣言したテーブルは、TableSet のパラメーターとして書いて初めてロードされます。

```csharp
public partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable);
}
```

- テーブルの `Records` でシートのすべてのレコードを読み取ります。`Records` は `ImmutableArray<ItemRecord>` で、CSV の行の順序を保ちます。
- テーブルは `StaticDataTable<レコード>` を直接継承します。ほかのクラスを経由して継承すると、プロジェクトのビルドがエラーで停止します。
- コンストラクターを宣言しなければ、ソース ジェネレーターが生成します。自分で宣言するときは、`ImmutableArray<レコード>` を 1 つ受け取るコンストラクターとして宣言します。
- レコード、テーブル、TableSet は同じプロジェクトに宣言します。

ロードの方法は[ロードと検索](./03-load.md)で説明します。

## キーによる検索

レコードのパラメーターの 1 つに `[Key]` を適用すると、ソース ジェネレーターがテーブルに `Get` と `TryGet` を生成します。テーブルに書き足すものはありません。

```csharp
var tables = staticData.Current;

var sword = tables.ItemTable.Get(2);

if (tables.ItemTable.TryGet(99, out var item))
{
    Console.WriteLine(item.Name);
}
```

|メソッド|キーがないとき|
|-|-|
|`Get(key)`|`KeyNotFoundException` をスローします|
|`TryGet(key, out record)`|`false` を返します|

`Get` がスローする例外のメッセージは次のとおりです。

```
'ItemRecord' にキー '99' が見つかりません。
```

- `[Key]` を適用できるのはレコードごとにパラメーター 1 つだけで、nullable のパラメーターには適用できません。
- `[Key]` を適用した列は、値が行ごとに異なっていなければなりません。同じ値が 2 回あると、抽出とロードが失敗します。
- ソース ジェネレーターは、`[Key]` のないレコードのテーブルには `Get` と `TryGet` を生成しません。
- キーの型を受け取る `Get` や `TryGet` をテーブルに自分で宣言している場合は、生成しません。

### キー インデックスを作らない設定

キーはあってもキーで検索することがないテーブルには、`[NoKeyIndex]` を適用します。`Get` と `TryGet` を生成しないので、インデックス 1 つ分のメモリとロード時間が減ります。

```csharp
[NoKeyIndex]
public partial class HeroTable : StaticDataTable<HeroRecord>;
```

`[NoKeyIndex]` を適用しても、キーの値が重複していないかはそのまま検査します。

## キー以外の列による検索

キー以外の列で検索するには、テーブルにインデックスを自分で置きます。インデックスは 2 種類あります。

|インデックス|使う場面|`Get` の結果|
|-|-|-|
|`UniqueIndex<キー, レコード>`|値が行ごとに異なる列|レコード 1 つ。なければ `KeyNotFoundException`|
|`MultiIndex<キー, レコード>`|同じ値の行が複数ある列|レコードのリスト。なければ空のリスト|

名前でアイテムを 1 つ検索し、分類でアイテムを複数検索するテーブルです。

```csharp
using System.Collections.Immutable;
using Sdp.Table;

public partial class ItemTable : StaticDataTable<ItemRecord>
{
    private readonly UniqueIndex<string, ItemRecord> byName;
    private readonly MultiIndex<ItemCategory, ItemRecord> byCategory;

    public ItemTable(ImmutableArray<ItemRecord> records)
        : base(records)
    {
        byName = new UniqueIndex<string, ItemRecord>(records, x => x.Name);
        byCategory = new MultiIndex<ItemCategory, ItemRecord>(records, x => x.Category);
    }

    public ItemRecord GetByName(string name)
    {
        return byName.Get(name);
    }

    public IReadOnlyList<ItemRecord> GetByCategory(ItemCategory category)
    {
        return byCategory.Get(category);
    }
}
```

```csharp
var shield = tables.ItemTable.GetByName("Shield");
var weapons = tables.ItemTable.GetByCategory(ItemCategory.Weapon);
```

- インデックスはコンストラクターで作ります。コンストラクターは `ImmutableArray<ItemRecord>` を 1 つ受け取り、`base` に渡します。
- `[Key]` によって生成される `Get`、`TryGet` は、インデックスを自分で置いたテーブルでもそのまま使えます。
- `UniqueIndex` にも `TryGet` があります。値がない場合がある検索には `TryGet` を公開します。
- `UniqueIndex` は、作るときに値が重複していないかを検査します。同じ名前のアイテムが 2 つあると、`InvalidOperationException` をスローしてロードが失敗します。`LoadAsync` は、この例外を `AggregateException` の `InnerExceptions` に入れてスローします。

```
'ItemRecord' でキー 'Sword' が重複しています。
```

## テーブルで行う追加の検証

列 1 つの値は `[Range]` のような Attribute で検査します。複数の行をあわせて見る必要がある規則は Attribute では書けないので、テーブルの `Validate` をオーバーライドして検査します。規則に違反していたら例外をスローします。

すべての分類にアイテムが 1 つ以上あるかを検査する例です。

```csharp
public partial class ItemTable : StaticDataTable<ItemRecord>
{
    protected override void Validate()
    {
        foreach (var category in Enum.GetValues<ItemCategory>())
        {
            if (!Records.Any(x => x.Category == category))
            {
                throw new InvalidOperationException($"'{category}' 分類のアイテムがありません。");
            }
        }
    }
}
```

- `Validate` はテーブルが作られた直後に呼び出されます。例外をスローするとロードが失敗します。スローした例外は、`LoadAsync` がスローする `AggregateException` の `InnerExceptions` に入っています。
- `Validate` はロードするときにだけ実行されます。抽出ツールはこの検査を行いません。列 1 つで検査できる規則は、Attribute で宣言しておけば、データ担当者が抽出するときに前もって確認できます。
- ほかのテーブルの値を指す列は、`Validate` ではなく `[ForeignKey]` で検査します。方法は[テーブル間の参照の検証](./02-foreign-keys.md)で説明します。

## 次に読むもの

- ほかのシートの値を指す列は、[テーブル間の参照の検証](./02-foreign-keys.md)で説明します。
- 宣言したテーブルをロードする方法と再ロードする方法は、[ロードと検索](./03-load.md)で説明します。
- 複数のテーブルをまとめて検索する方法は、[ビューの定義](./04-views.md)で説明します。
- テーブルとインデックスのすべてのメンバーは、[`StaticDataTable`](../reference/classes/StaticDataTable.md)、[`UniqueIndex`](../reference/classes/UniqueIndex.md)、[`MultiIndex`](../reference/classes/MultiIndex.md) で説明します。
- 抽出とロードで行う検査の全一覧は、[検証](../reference/validation.md)で説明します。
- プロジェクトをビルドするときに出る `SDP` エラーの意味と修正方法は、[診断コード](../reference/diagnostics.md)で説明します。

---

[目次](../README.md)

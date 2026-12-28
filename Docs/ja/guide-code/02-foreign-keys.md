# テーブル間の参照の検証

あるシートの列がほかのシートの値を指すときに、その値が実際にあるかを検査するように宣言する方法を説明します。クエストの報酬アイテム ID がアイテムのシートにあるかを確かめる検査が、その例です。

## 宣言が必要な理由

抽出ツールはシートを 1 つずつ読み取るので、ほかのシートの値を知りません。そのため、存在しないアイテム ID を書いたクエストのシートでも、抽出は成功します。何も宣言しなければ、この誤りは、プログラムがその ID でアイテムを検索して失敗するときになって初めて明らかになります。

参照する列に `[ForeignKey]` か `[SwitchForeignKey]` を適用すると、Sdp はデータをロードするときにすべての行の参照を検査します。1 つでも一致しなければロードが失敗し、どのシートのどの値が一致しなかったかを知らせます。

|Attribute|使う場面|
|-|-|
|`[ForeignKey]`|列がいつも同じテーブルを指すとき|
|`[SwitchForeignKey]`|同じレコードのほかの列の値によって、指すテーブルが変わるとき|

## `[ForeignKey]` の宣言

[クイック スタート](../01-getting-started.md)の `QuestRecord.RewardItemId` がアイテムの `Id` を指すように宣言します。

```csharp
[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    string Title,
    [ForeignKey("ItemTable", "Id")] int RewardItemId);
```

|引数|意味|
|-|-|
|1 番目 `"ItemTable"`|参照先のテーブル。**TableSet のパラメーター名**を書きます。テーブルの型名ではありません|
|2 番目 `"Id"`|そのテーブルのレコードで指すパラメーターの名前|

```csharp
public sealed partial record TableSet(
    ItemTable ItemTable,
    HeroTable HeroTable,
    QuestTable QuestTable);
```

TableSet のパラメーターを `ItemTable Items` と宣言している場合は、`[ForeignKey("Items", "Id")]` と書きます。

参照先にできるものには条件があります。

- 参照先のテーブルが同じ TableSet にある必要があります。
- 参照先の列は単一値でなければなりません。コレクションの列は参照先にできません。
- 2 つの列の型が同じである必要があります。`int` の列は `int` の列を指します。キーが `ItemId(int Value)` のような厳密に型指定されたラッパーであるテーブルは、ラッパーが包んでいる型の列でも指せます。この場合は `int` の列で指します。キーが enum であるテーブルも、ほかの型の列で指せます。この場合については[キーが enum であるテーブルを指す場合](#キーが-enum-であるテーブルを指す場合)で説明します。
- `[ForeignKey]` を適用した `int` の列は、値がない場合がある列 (`int?`) を指せません。反対に、`int?` の列は `int` の列と `int?` の列のどちらも指せます。
- 参照先の列に `[Key]` がなくてもかまいません。名前の列のように、キーでない列も指せます。外部キーの検査にインデックスは必要ありません。プログラムでその列からレコードをすばやく検索するには、そのテーブルに[インデックス](./01-record-and-table.md#キー以外の列による検索)を置きます。
- 同じテーブルの列も指せます。前提クエストがその例です。
- `[ForeignKey]` は 1 つのパラメーターに 1 つだけ適用します。
- 検査するのは、TableSet に入れたテーブルのレコードだけです。TableSet に入れていないテーブルのレコードは、宣言が間違っていてもエラーになりません。

## 検査のタイミングと失敗したとき

検査は 2 回に分けて行います。

|タイミング|検査する内容|失敗したときの結果|
|-|-|-|
|プロジェクトをビルドするとき|宣言が正しいか。テーブルと列の名前、型|`SDP` で始まるエラーでビルドが停止します|
|`LoadAsync` でロードするとき|シートに書いた値が参照先のテーブルにあるか|`AggregateException` をスローし、`Current` は変わりません|

`Quests` シートのある行に、アイテムのシートにない `9` を書いた場合、`LoadAsync` は `AggregateException` をスローします。例外のメッセージは `外部キーの検証に失敗しました。` で始まり、一致しなかった値は `InnerExceptions` に 1 つずつ入っています。

```
Excel ファイル 'GameItems' のシート 'Quests': 'QuestRecord.RewardItemId' の値 '9' が 'ItemTable.Id' にありません。
```

- メッセージは修正する Excel ファイルとシートの名前で始まります。
- レコードに `[Key]` を適用したパラメーターがあれば、`'QuestRecord[Id=2].RewardItemId'` のように、その行のキーの値もあわせて表示されます。
- 一致しなかった値が複数あれば、`InnerExceptions` に値ごとに 1 つずつ入ります。
- エラー メッセージは実行環境の表示言語に従います。このドキュメントの例は日本語です。

```csharp
try
{
    await staticData.LoadAsync("./csv");
}
catch (AggregateException exception)
{
    var messages = exception.InnerExceptions
        .Select(inner => inner.Message)
        .ToList();
}
```

`messages` は、画面やエディター ウィンドウに表示するメッセージです。エラーの内容は Sdp がすでにログに記録しているので、`catch` でもう一度ログに記録することはしません。ログの形は[ログ](./03-load.md#ログ)で説明します。

抽出ツールはこの検査を行いません。データを提出する前に一致しない値を見つけるには、抽出した CSV を一度ロードしてみる必要があります。これを自動で行う方法は[ビルド パイプラインの構成方法](./05-build-pipeline.md)で説明します。

## 値がない場合がある列

```csharp
[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    string Title,
    [ForeignKey("ItemTable", "Id")] int RewardItemId,
    [NullString("-")][ForeignKey("QuestTable", "Id")] int? PrevQuestId);
```

値がない行は検査せず、値がある行だけを検査します。`PrevQuestId` は `int?` ですが、参照先の `Id` 列は `int` でもかまいません。

## コレクションの列

```csharp
[StaticDataRecord("GameItems", "Heroes")]
public sealed partial record HeroRecord(
    int Id,
    string Name,
    [SingleColumnCollection(",")][ForeignKey("ItemTable", "Id")] ImmutableArray<int> StartItemIds);
```

要素ごとに検査します。1 つのセルに続けて書くコレクションでも、複数のセルに分けて書くコレクションでも同じです。

一致しなかった要素は、メッセージに番号付きで表示されます。`StartItemIds` のセルに `2,7` を書き、アイテムのシートに `7` がない場合は、次のように表示されます。番号は 0 から数えます。

```
Excel ファイル 'GameItems' のシート 'Heroes': 'HeroRecord.StartItemIds[1]' の値 '7' が 'ItemTable.Id' にありません。
```

要素に値がない場合があるコレクション (`ImmutableArray<int?>`) にも適用できます。値がない要素は飛ばし、値がある要素だけを検査します。

## ネストされたレコードのパラメーター

ネストされたレコードのパラメーターにも `[ForeignKey]` を適用できます。モンスターが落とすアイテムを、ネストされたレコードのコレクションとして宣言した例です。

```csharp
public sealed record Drop(
    [ForeignKey("ItemTable", "Id")] int ItemId,
    int Rate);

[StaticDataRecord("GameItems", "Monsters")]
public sealed partial record MonsterRecord(
    [Key] int Id,
    string Name,
    [Length(3)] ImmutableArray<Drop> Drops);
```

`Monsters` シートのヘッダーは `Drops[0].ItemId`、`Drops[0].Rate`、`Drops[1].ItemId` のように続き、検査は `ItemId` のセルごとに行います。一致しなかった値を知らせるメッセージには、ヘッダーと同じパスが表示されます。`Drops[2].ItemId` のセルに、アイテムのシートにない `9` を書いた場合は、次のように表示されます。

```
Excel ファイル 'GameItems' のシート 'Monsters': 'MonsterRecord[Id=1].Drops[2].ItemId' の値 '9' が 'ItemTable.Id' にありません。
```

## 値によって参照先のテーブルが異なる場合

報酬の種類がアイテムならアイテムのシートを、通貨なら通貨のシートを指す列は、`[SwitchForeignKey]` で宣言します。種類ごとに 1 行ずつ適用します。

```csharp
public enum RewardKind
{
    Item,
    Currency,
}

[StaticDataRecord("GameItems", "Rewards")]
public sealed partial record RewardRecord(
    [Key] int Id,
    RewardKind Kind,
    [SwitchForeignKey(nameof(Kind), "Item", "ItemTable", "Id")]
    [SwitchForeignKey(nameof(Kind), "Currency", "CurrencyTable", "Id")]
    int TargetId,
    int Amount);
```

|引数|意味|
|-|-|
|1 番目 `nameof(Kind)`|条件列。同じレコードにあるパラメーターの名前|
|2 番目 `"Item"`|条件列がこの値のときに、この行を適用します。文字列で書き、条件列の型に合わせて読み取ります。enum ならメンバー名、数値なら数値、`bool` なら `"true"` か `"false"` です|
|3 番目 `"ItemTable"`|そのときの参照先のテーブル。TableSet のパラメーター名|
|4 番目 `"Id"`|そのテーブルのレコードで指すパラメーターの名前|

`Rewards` シートが次のとおりなら、4 行目までは通過し、5 行目で失敗します。通貨のシートに `9` がないためです。

|       | **A** | **B**    | **C**    | **D**  |
|-------|-------|----------|----------|--------|
| **1** | Id    | Kind     | TargetId | Amount |
| **2** | 1     | Item     | 1        | 10     |
| **3** | 2     | Currency | 1        | 500    |
| **4** | 3     | Item     | 2        | 1      |
| **5** | 4     | Currency | 9        | 100    |

```
Excel ファイル 'GameItems' のシート 'Rewards': 'RewardRecord[Id=4].TargetId' の値 '9' が 'CurrencyTable.Id' にありません (列 'Kind' の値が 'Currency' の場合)。
```

条件列の値がどの行にも一致しない行も失敗します。`RewardKind` に `Exp` を追加し、`[SwitchForeignKey]` はそのままにした場合、`Kind` が `Exp` である行で次のように表示されます。

```
Excel ファイル 'GameItems' のシート 'Rewards': 'RewardRecord[Id=5].TargetId': 列 'Kind' の値 'Exp' に一致する [SwitchForeignKey] の条件がありません。
```

- 1 つのパラメーターに適用した `[SwitchForeignKey]` は、すべて同じ条件列を使う必要があります。
- 同じ条件値は 2 回書けません。
- 1 つのパラメーターに `[ForeignKey]` と `[SwitchForeignKey]` を同時には適用できません。
- `[SwitchForeignKey]` を適用した `int` の列は、値がない場合がある列 (`int?`) も指せます。参照先の列の値が空である行は、検索の対象から外れます。

## キーが enum であるテーブルを指す場合

キーを enum で宣言したテーブルは、同じ enum 型の列だけでなく、数値の列と `string` の列でも指せます。外部キー列のセルは、参照先の列のセルと同じ規則で読み取ります。キー列はメンバー名と数値を受け付けるので、キーを指す列も両方を受け付けます。

```csharp
public enum SkillId
{
    Fireball = 1001,
    Heal = 1002,
}

[StaticDataRecord("GameItems", "Skills")]
public sealed partial record SkillRecord(
    [Key] SkillId Id,
    string Name);

[StaticDataRecord("GameItems", "SkillBooks")]
public sealed partial record SkillBookRecord(
    int Id,
    [ForeignKey("SkillTable", "Id")] SkillId Skill,
    [ForeignKey("SkillTable", "Id")] int SkillNumber,
    [ForeignKey("SkillTable", "Id")] string SkillName);
```

|列の型|セルに書く値|検索の方法|
|-|-|-|
|`SkillId`|`Heal` か `1002`|セルを enum キーのセルと同じ規則で読み取り、同じ enum 値を検索します。`1003` のように、メンバーとして宣言していない数値も書けます|
|`int`|`1002`|数値が同じ enum 値を検索します。列の型は enum の基になる型と同じでなければなりません。`enum SkillId : byte` と宣言している場合は、`byte` の列で指します|
|`string`|`Heal` か `1002`|セルを enum キーのセルと同じ規則で読み取り、その enum 値を検索します。メンバー名は大文字と小文字まで一致している必要があります。`string` の列は抽出するときにはどんな文字でも受け付け、値が正しいかどうかはロードするときに検査します|

`SkillBooks` シートの `SkillName` のセルに、スキルのシートにない `Meteor` を書いた場合は、次のように表示されます。

```
Excel ファイル 'GameItems' のシート 'SkillBooks': 'SkillBookRecord.SkillName' の値 'Meteor' が 'SkillTable.Id' にありません。
```

- `[SwitchForeignKey]` では、行ごとに参照先のキーの型が違っていてもかまいません。`int TargetId` という 1 つの列で、キーが `int` であるアイテムのテーブルと、キーが enum であるスキルのテーブルを一緒に指せます。
- キーが `SkillKey(SkillId Value)` のように enum を包んだ厳密に型指定されたラッパーであるテーブルも同じです。`SkillKey` の列、`SkillId` の列、数値の列、`string` の列で指すことができ、セルに書く値も上の表と同じです。
- キーとして使う enum は、`Fireball = 1001` のようにすべてのメンバーに値を書く必要があります。値を書いていないと、メンバーを追加したり順序を変えたりしたときに数値が変わり、シートに書いた数値が別のメンバーを指すようになります。値のないメンバーがあると、プロジェクトのビルドが `SDP0037` のエラーで停止します。

### キー以外の enum 列を指す場合

`[Key] int Id, SkillId Skill` と宣言したレコードの `Skill` のように、キー以外の enum 列も指せます。この列のセルにはメンバー名だけを書くので、それを指す列にもメンバー名を書きます。メンバーの数値を書くのは数値の列だけです。

|列の型|セルに書く値|理由|
|-|-|-|
|`SkillId`|`Heal`|参照先の列のセルと同じ規則なので、メンバー名のみ可能|
|`int`|`1002`|数値の列には名前を書けないので、メンバーの数値を書きます。その数値のメンバーが参照先の列にある必要があります|
|`string`|`Heal`|参照先の列のセルと同じ規則なので、メンバー名のみ可能。`1002` は不可|

- 数値の列で指す enum は、`Fireball = 1001` のようにすべてのメンバーに値を書く必要があります。値のないメンバーがあると、プロジェクトのビルドが `SDP0233` のエラーで停止します。`SkillId` の列と `string` の列は名前で指すので、値を書いていない enum も指せます。
- `string` の列は、参照先の列に `[Key]` がある場合にだけ数値を受け付けます。参照先の列がキーを指す外部キー列で、`1003` のような数値が入っていても、メンバー名だけを受け付けます。数値で指すには、キーのあるテーブルを直接指します。
- `SkillId` を `[Key]` として使うレコードが別にあると、`SkillId` 型の外部キー列は抽出するときに数値も受け付けます。抽出ツールは外部キーがどの列を指すかを知らないためです。その数値のメンバーが参照先の列にあるかどうかは、ロードするときに検査します。

## 次に読むもの

- 2 つの Attribute のすべての引数と、条件値を書く形式は、[`[ForeignKey]`](../reference/attributes/ForeignKey.md) と [`[SwitchForeignKey]`](../reference/attributes/SwitchForeignKey.md) で説明します。
- プロジェクトをビルドするときに出る `SDP` エラーの意味と修正方法は、[診断コード](../reference/diagnostics.md)で説明します。
- `LoadAsync` と `Current` は[ロードと検索](./03-load.md)で説明します。
- データ担当者がこのエラーに出会ったときに読むドキュメントは、[抽出によるデータの確認](../guide-data/02-extract.md)です。

---

[目次](../README.md)

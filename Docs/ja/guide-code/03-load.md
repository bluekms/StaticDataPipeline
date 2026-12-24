# ロードと検索

抽出した CSV をプログラムでロードし、テーブルを検索する方法を説明します。データを再ロードする方法と、ロードが失敗したときに起きることもあわせて扱います。

例は[クイック スタート](../01-getting-started.md)の `GameItems` を引き続き使います。

## StaticDataManager と TableSet

ロードは `StaticDataManager<TableSet>` を継承した型が担当します。ロードするテーブルは、**TableSet** レコードのパラメーターとして書きます。

```csharp
using Microsoft.Extensions.Logging;
using Sdp.Manager;

public partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

宣言が次の規則に合っていないと、プロジェクトをビルドするときにエラーになります。

- `StaticDataManager` を継承した型は `partial` で宣言します。
- TableSet は record として宣言し、`partial` を指定します。
- TableSet のテーブルのパラメーターには `?` を付けません。TableSet に書いたテーブルは、常にすべてロードします。
- TableSet とテーブルは、`StaticDataManager` を継承した型と同じプロジェクトに宣言します。

コンストラクターに渡した `ILogger` には、ロードにかかった時間が記録されます。記録される内容は[ログ](#ログ)で説明します。

## LoadAsync

`LoadAsync` は 2 種類あります。

|形|使う場所|
|-|-|
|`LoadAsync(string csvDir)`|CSV フォルダーをファイル パスで読み取れる場所。サーバーと PC のプログラムがこれに当たります|
|`LoadAsync(Func<string, Task<string>> readCsvAsync)`|ファイル パスで読み取れない場所。Unity の Android の StreamingAssets や、ダウンロードしたデータがこれに当たります|

フォルダーのパスを渡すと、そのフォルダーからテーブルごとに `{ファイル}.{シート}.csv` を読み取ります。

```csharp
var staticData = new GameStaticData(logger);
await staticData.LoadAsync("./csv");
```

読み取りデリゲートは、CSV ファイルの名前を受け取り、そのファイルの内容を返します。Sdp は `GameItems.Items.csv` のようなファイル名だけを渡し、そのファイルをどこからどのように読み取るかはデリゲートが決めます。

```csharp
await staticData.LoadAsync(fileName => File.ReadAllTextAsync(Path.Combine("./csv", fileName)));
```

- デリゲートはファイルごとに 1 回ずつ呼び出されます。
- 呼び出しはすべて、`LoadAsync` を呼び出したスレッドで行われます。読み取ったあとの解析と検査は、そのスレッドに戻らずに実行されます。
- Unity で使う例は [Unity での使用](./06-unity.md)で説明します。

## ロードの順序

`LoadAsync` は、新しいデータをすべて読み取って検査したあとで、`Current` をアトミックに置き換えます。

![ロードの順序。テーブルごとの CSV の読み取りと検査、外部キーの検査、StaticDataManager.Validate を順に通過すると、Current を置き換えます。3 つの段階のうち 1 つでも失敗すると、Current はそのまま維持されます。](./images/load-flow.svg)

|順序|処理内容|
|-|-|
|1|TableSet のテーブルごとに CSV を読み取ってレコードにします。型、`[Range]`、`[RegularExpression]` のような列の条件と `[Key]` の重複を検査し、テーブルの `Validate` を呼び出します|
|2|すべてのテーブルがロードされたら、`[ForeignKey]` を適用した列の値が参照先のテーブルにあるかを検査します|
|3|`StaticDataManager` を継承した型で `Validate` をオーバーライドしていれば、呼び出します|
|4|`Current` を新しい TableSet にアトミックに置き換え、かかった時間をログに記録します。読み取る側は、古い TableSet と新しい TableSet のどちらか一方を完全な形で受け取ります|

- 手順 1 では、テーブルを非同期で同時にロードします。すべてのテーブルの読み取りを先に開始しておいてまとめて待つので、あるテーブルのファイルを読み取っている間に、ほかのテーブルのロードが止まることはありません。
- 1 つのテーブルが失敗しても、残りのテーブルを最後までロードします。そのため、失敗したテーブルが複数あっても、エラーを一度にすべて確認できます。
- 列の条件は、CSV を抽出するときとロードするときの両方で検査します。抽出したあとに CSV が変わっていても、誤った値はロードで検出されます。

外部キーを宣言する方法は[テーブル間の参照の検証](./02-foreign-keys.md)で、テーブルの `Validate` は[レコードとテーブルの追加](./01-record-and-table.md)で説明します。

### 複数のテーブルをあわせて見る検証

複数のテーブルをあわせて見る必要がある規則は、`StaticDataManager` を継承した型の `Validate` に書きます。外部キーの検査まで通過した TableSet を受け取るので、`[ForeignKey]` を適用した列の値でほかのテーブルのレコードを検索してもかまいません。次は、価格が 0 のアイテムはクエストの報酬にできないという規則の例です。このプロジェクトでは、`RewardItemId` に `[ForeignKey("ItemTable", "Id")]` を適用してあります。

```csharp
public partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);

    protected override void Validate(TableSet tableSet)
    {
        foreach (var quest in tableSet.QuestTable.Records)
        {
            var reward = tableSet.ItemTable.Get(quest.RewardItemId);
            if (reward.Price == 0)
            {
                throw new InvalidOperationException($"クエスト {quest.Id} の報酬アイテム {reward.Id} は価格が 0 のため、報酬として使用できません。");
            }
        }
    }
}
```

規則に違反していたら、`Validate` で例外をスローします。スローした例外は `LoadAsync` を呼び出した場所にそのまま伝わり、`Current` は置き換えられません。

## Current による検索

ロードしたテーブルは `Current` から取り出します。**`Current` は 1 回だけ読み取って変数に入れ、その変数からテーブルを取り出します**。

```csharp
var tables = staticData.Current;

foreach (var quest in tables.QuestTable.Records)
{
    var reward = tables.ItemTable.Get(quest.RewardItemId);
    Console.WriteLine($"{quest.Title}: {reward.Name}");
}
```

```
First Steps: Potion
Forge a Sword: Sword
```

`Current` は読み取るたびにその時点の TableSet を返します。2 回読み取る間にデータが再ロードされていると、別々の TableSet を受け取ることになります。

```csharp
// この 2 行の間にデータが再ロードされると、questTable は古いデータ、itemTable は新しいデータになります。
var questTable = staticData.Current.QuestTable;
var itemTable = staticData.Current.ItemTable;
```

![Current を 1 回だけ読み取った場合と、テーブルごとに読み取った場合の比較。1 回だけ読み取ると、処理 A はそのとき受け取った TableSet から QuestTable と ItemTable を取り出すので、処理の途中でデータが再ロードされても、2 つのテーブルはどちらも古いデータです。再ロードのあとに始まった処理 B は、2 つのテーブルがどちらも新しいデータです。テーブルごとに読み取ると、処理 A では、再ロードの前に受け取った QuestTable は古いデータ、そのあとに受け取った ItemTable は新しいデータになります。](./images/current-read-once.svg)

- `GameStaticData` に `ItemTable` のようなプロパティを別に用意しない理由も同じです。プロパティを 2 回読み取ると、`Current` を 2 回読み取ることになります。
- 一度受け取った TableSet と、その中のテーブル、レコードは変わりません。複数のスレッドから同時に読み取ってもかまいません。
- 最初のロードが終わる前の `Current` は `null` です。ロードが終わったかを知らせるプロパティは別に用意されていないので、最初の `LoadAsync` が終わってから検索を始めます。

ビューもあわせて宣言したプロジェクトでは、`Current` が `Current.Tables` と `Current.Views` に分かれます。[ビューの定義](./04-views.md)で説明します。

## 再ロード

データを再ロードするには、`LoadAsync` をもう一度呼び出します。

```csharp
await staticData.LoadAsync("./csv");
```

- 新しいデータのロードと検査がすべて終わったあとで、`Current` を置き換えます。それまで `Current` は古いデータを返すので、サービスを止める必要はありません。
- **再ロードの途中で失敗すると、`Current` は古いデータのままです**。誤ったデータが提出されても、プログラムは最後に成功したデータで動作し続けます。

`LoadAsync` が終わる前に同じオブジェクトの `LoadAsync` をもう一度呼び出すと、あとの呼び出しが `InvalidOperationException` で失敗します。先に始めたロードはそのまま進みます。

```
LoadAsync はすでに実行中です。同時ロードはサポートされていません。
```

## 失敗したとき

ロードが失敗すると、`LoadAsync` が例外をスローします。どの段階で失敗したかによって例外が異なります。

|失敗した場所|例外|例外のメッセージの先頭|
|-|-|-|
|テーブルのロード|`AggregateException`|`1 つ以上のテーブルのロードに失敗しました。`|
|外部キーの検査|`AggregateException`|`外部キーの検証に失敗しました。`|
|オーバーライドした `Validate`|`Validate` でスローした例外|自分で書いたメッセージ|

`AggregateException` の `Message` は、上のメッセージのあとに内側の例外のメッセージが括弧付きで続く形です。エラーは `InnerExceptions` に 1 つずつ入っています。テーブルのロードでは失敗したテーブルごとに 1 つ、外部キーの検査では参照先のテーブルにない値ごとに 1 つです。CSV ファイルがないテーブルのエラーは `FileNotFoundException` です。

```csharp
try
{
    await staticData.LoadAsync("./csv");
}
catch (AggregateException error)
{
    var messages = error.InnerExceptions
        .Select(inner => inner.Message)
        .ToList();
}
```

`messages` は、画面やエディター ウィンドウに表示するメッセージです。`Items` シートの `Price` の 1 つが `2000000` である CSV をロードすると、次のメッセージが 1 つ入っています。

```
Excel ファイル 'GameItems' のシート 'Items' (レコード ItemRecord、CSV 3 行目): 列 'Price' の値 '2000000' は '0' から '1000000' までの範囲でなければなりません。
```

- エラーは CSV ファイルではなく、修正する場所である Excel ファイルとシートを示します。行は CSV の行番号で、ヘッダーが 1 行目です。
- `LoadAsync` は、1 つのテーブルで最初に見つけたエラー 1 つだけを知らせます。抽出ツールは 1 つのシートのエラーをすべて表示します。
- **Sdp は、失敗したロードのエラーを、コンストラクターに渡した `ILogger` に `Error` ログ 1 件として記録します**。形は下の[ログ](#ログ)で説明します。エラーの内容はすでにログにあるので、`catch` でもう一度ログに記録することはしません。
- エラー メッセージは実行環境の表示言語に従います。このドキュメントの例は日本語です。

エラー メッセージの全一覧は[検証](../reference/validation.md)で説明します。

## ログ

ロードすると、コンストラクターに渡した `ILogger` に次の内容が記録されます。

|レベル|メッセージ|タイミング|
|-|-|-|
|`Information`|`LoadAsync 完了 (12ms)`|`Current` を置き換えたあとに 1 回|
|`Error`|`LoadAsync 失敗 (12ms、エラー 2 件)`|ロードが失敗して例外をスローする前に 1 回。次の行からエラーを 1 行に 1 つずつ書きます|
|`Warning`|`LoadAsync キャンセル (12ms)`|エラーがすべてキャンセル (`OperationCanceledException`) のとき、`Error` ログの代わりに 1 回。エラーは書きません|
|`Trace`|`テーブル 'ItemTable' のロード完了 (3ms)`|テーブルを 1 つロードするたび|
|`Trace`|`ビュー 'QuestRewardView' のビルド完了 (1ms)`|ビューを 1 つビルドするたび。ビューを宣言したプロジェクトでだけ記録されます|

`Items` シートの `Price` の 1 つが `2000000` で、`Heroes` シートの `Level` の 1 つが `high` である CSV をロードすると、`Error` ログが 1 件、次のように記録されます。

```
LoadAsync 失敗 (12ms、エラー 2 件)
Excel ファイル 'GameItems' のシート 'Items' (レコード ItemRecord、CSV 3 行目): 列 'Price' の値 '2000000' は '0' から '1000000' までの範囲でなければなりません。
Excel ファイル 'GameItems' のシート 'Heroes' (レコード HeroRecord、CSV 3 行目): 列 'Level' の値 'high' を int 型として読み取れません。
```

- エラーの 1 行は例外の `Message` と同じです。`AggregateException` であれば `InnerExceptions` ごとに 1 行で、オーバーライドした `Validate` でスローした例外も、そのメッセージが 1 行で記録されます。
- エラーが複数あっても、ロガーの呼び出しは 1 回だけです。
- 読み取りデリゲートがキャンセルされて、エラーがすべて `OperationCanceledException` であれば、`Error` ログは記録せず、`Warning` で `LoadAsync キャンセル (12ms)` の 1 行だけを記録します。キャンセルとほかのエラーが一緒にあれば、`Error` ログにすべて書きます。

テーブルごとにかかった時間を見るには、ログの最小レベルを `Trace` に下げます。メッセージの中の名前は、TableSet と ViewSet のパラメーター名です。

## 次に読むもの

- ほかのテーブルの値を指す列の検査は、[テーブル間の参照の検証](./02-foreign-keys.md)で説明します。
- ロードしたテーブルから検索用のデータ構造を前もって作っておく方法は、[ビューの定義](./04-views.md)で説明します。
- ファイル パスで読み取れない環境でロードする例は、[Unity での使用](./06-unity.md)で説明します。
- テーブルを DI コンテナーに登録して使う方法は、[DI コンテナーへの登録](./07-dependency-injection.md)で説明します。
- `StaticDataManager` のメンバーは [`StaticDataManager`](../reference/classes/StaticDataManager.md) で説明します。
- ビルドするときに出る `SDPxxxx` エラーは[診断コード](../reference/diagnostics.md)で説明します。

---

[目次](../README.md)

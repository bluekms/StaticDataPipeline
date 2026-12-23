<!-- source: Docs/ko/guide-code/04-views.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# ビューの定義

**ビュー**は、複数のテーブルを組み合わせたり加工したりして作った検索用のデータを保持するクラスです。Sdp はデータをロードするたびにビューを 1 回ビルドしておき、プログラムはビルド済みのビューから検索だけを行います。このドキュメントでは、ビューを宣言して使う方法を説明します。

## ビューを使う場面

プログラムでは、複数のシートを組み合わせた結果がよく必要になります。

- クエストを完了したユーザーに、そのクエストの報酬アイテムを付与する場合
- 複数のテーブルを組み合わせて、合計を出したり、条件に合うものだけを選び出したりしたデータを検索する場合

このような結果は、検索するたびに探し直すのではなく、`StaticDataView` を継承したビューに入れておきます。Sdp は、`LoadAsync` でテーブルをすべてロードして検証したあとにビューをビルドします。そのため、ビューは検証が終わったテーブルだけを読み取ります。

![ビューをビルドするタイミング。テーブルのロード、ビューのビルド、Current の置き換えの順に進みます。](./images/view-load-flow.svg)

## 例のレコード

[クイック スタート](../01-getting-started.md)の `GameItems` を引き続き使います。`QuestRecord` の `RewardItemId` には `[ForeignKey]` を適用してあります。Sdp はロードするときに、報酬アイテムが `Items` シートに実際にあるかを検査します。`[ForeignKey]` は[テーブル間の参照の検証](./02-foreign-keys.md)で説明します。

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    [Range(0, 1_000_000)] int Price,
    ItemCategory Category);

[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    [RegularExpression(@"^.{1,50}$")] string Title,
    [ForeignKey("ItemTable", "Id")] int RewardItemId);
```

## ビューの宣言

ビューは `StaticDataView<TableSet>` を継承し、TableSet を 1 つ受け取るコンストラクターを置きます。コンストラクターが終わった時点で、ビューはすぐに検索できる状態でなければなりません。そのため、検索に使うインデックスとコレクションは、コンストラクターですべて作ります。

クエストと報酬アイテムを組み合わせたビューです。

```csharp
using Sdp.Table;
using Sdp.View;

public sealed partial record QuestReward(QuestRecord Quest, ItemRecord RewardItem);

public partial class QuestRewardView(GameStaticData.TableSet tables)
    : StaticDataView<GameStaticData.TableSet>(tables)
{
    private readonly UniqueIndex<int, QuestReward> byQuestId = Build(tables);

    public QuestReward Get(int questId)
    {
        return byQuestId.Get(questId);
    }

    private static UniqueIndex<int, QuestReward> Build(GameStaticData.TableSet tableSet)
    {
        var rewards = new List<QuestReward>();
        foreach (var quest in tableSet.QuestTable.Records)
        {
            var rewardItem = tableSet.ItemTable.Get(quest.RewardItemId);
            rewards.Add(new QuestReward(quest, rewardItem));
        }

        return new UniqueIndex<int, QuestReward>(rewards, reward => reward.Quest.Id);
    }
}
```

- **`partial`** は必ず指定します。ソース ジェネレーターが、TableSet からビューをビルドするコードをビューに追加します。
- **コンストラクターは、TableSet を 1 つ受け取るもの 1 つだけ**にします。ソース ジェネレーターが生成したコードが、このコンストラクターを呼び出します。
- 型引数として書く TableSet は、`GameStaticData` の TableSet と同じでなければなりません。
- ビューの中には、作り終えたインデックスとコレクションだけを `readonly` で置きます。ロードしたあとに変わる値は置きません。
- `QuestReward` は、ビューが返す結果の形にすぎません。シートから読み取るレコードではないので、`[StaticDataRecord]` を適用しません。
- `UniqueIndex` は[レコードとテーブルの追加](./01-record-and-table.md)で説明します。

## ViewSet への登録

`GameStaticData` がビルドするビューは、**ViewSet** レコードのパラメーターとして書きます。ViewSet は TableSet と同じ形です。継承する型は、型引数が 2 つの `StaticDataManager<TableSet, ViewSet>` に変えます。

```diff
-    : StaticDataManager<GameStaticData.TableSet>(logger)
+    : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>(logger)
```

ViewSet まで宣言した形は次のとおりです。

```csharp
using Microsoft.Extensions.Logging;
using Sdp.Manager;

public partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);

    public sealed partial record ViewSet(
        QuestRewardView QuestRewardView);
}
```

- ViewSet も `partial record` として宣言します。
- ViewSet のパラメーターは nullable で宣言しません。ロードが終わると、すべてのビューがビルドされています。
- ビューと ViewSet は、`GameStaticData` と同じプロジェクトにある必要があります。
- ビューを追加するときは、ビューのクラスを 1 つ宣言し、ViewSet にパラメーターを 1 行追加します。
- ビューが読み取るテーブルを TableSet から外すと、そのビューはコンパイルできなくなります。テーブルを外すときは、そのテーブルを読み取るビューのコードと ViewSet のパラメーターも一緒に外します。
- ビューが必要ないプロジェクトでは、型引数が 1 つの `StaticDataManager<TableSet>` をそのまま使います。

ビューや ViewSet の宣言が上の規則に合っていないと、プロジェクトのビルドが `SDP` で始まるエラーで停止します。各エラーの意味と修正方法は[診断コード](../reference/diagnostics.md)で説明します。

## ビューからの検索

ViewSet を置くと、`Current` がテーブルとビューの組に変わります。テーブルは `Current.Tables` から、ビューは `Current.Views` から取り出します。

```csharp
var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
await staticData.LoadAsync("./csv");

var current = staticData.Current;

var reward = current.Views.QuestRewardView.Get(2);
Console.WriteLine($"{reward.Quest.Title}: {reward.RewardItem.Name}");

Console.WriteLine(current.Tables.HeroTable.Records.Length);
```

```
Forge a Sword: Sword
2
```

- 型引数が 1 つの `StaticDataManager` から移行した場合は、`Current.ItemTable` と書いていた箇所を `Current.Tables.ItemTable` に直します。
- 1 つの処理の中でテーブルとビューを一緒に使うときは、上のように `Current` を変数に 1 回だけ受け取り、そこから取り出します。理由は[ロードと検索](./03-load.md)で説明します。

## 再ロードするとき

`LoadAsync` をもう一度呼び出すと、Sdp は新しいテーブルをロードし、そのテーブルからビューをすべてビルドし直します。ビューを別に更新するコードは必要ありません。

- テーブルとビューは 1 つの組として置き換えられます。新しいテーブルと古いビューが混ざって見える瞬間はありません。
- ロード、検証、ビューのビルドがすべて終わるまで、`Current` は古い組のままです。
- どの段階で失敗しても、`Current` は変わりません。古いデータをそのまま検索できます。

## ビューで行う検証

ビューをビルドしたあとに確認することがあれば、`Validate` をオーバーライドします。Sdp は、ビューをビルドした直後にそのビューの `Validate` を呼び出します。確認した内容が正しくなければ、`Validate` で例外をスローします。

1 つのアイテムが 2 つのクエストの報酬として重複していたら、ロードを失敗させる例です。ビューが作っておいた `byQuestId` から、クエストごとに報酬を取り出して確認します。

```csharp
public partial class QuestRewardView(GameStaticData.TableSet tables)
    : StaticDataView<GameStaticData.TableSet>(tables)
{
    // byQuestId、Get、Build は前の宣言と同じです。

    protected override void Validate()
    {
        var rewardByItemId = new Dictionary<int, QuestReward>();
        foreach (var quest in Tables.QuestTable.Records)
        {
            var reward = byQuestId.Get(quest.Id);
            var isFirst = rewardByItemId.TryAdd(reward.RewardItem.Id, reward);
            if (!isFirst)
            {
                var first = rewardByItemId[reward.RewardItem.Id];
                throw new InvalidOperationException($"アイテム '{reward.RewardItem.Name}' がクエスト '{first.Quest.Title}' とクエスト '{reward.Quest.Title}' の報酬として重複しています。");
            }
        }
    }
}
```

- コンストラクターが受け取った TableSet は、上の例のように、ビューの中で `Tables` プロパティからも読み取れます。
- コンストラクターでスローした例外と `Validate` でスローした例外は、同じように処理されます。

### 失敗したとき

ビューが 1 つ失敗しても、Sdp は残りのビューを最後までビルドしてみます。そのうえで、失敗したビューの例外を 1 つの `AggregateException` にまとめて `LoadAsync` からスローします。エラーを 1 つ修正して再実行したときに、別のビューのエラーに新たに出会うことが減ります。

`Quests` シートで `First Steps` の `RewardItemId` を `2` に変えてロードすると、例外の `Message` は次のとおりです。

```
1 つ以上のビューのビルドに失敗しました。 (QuestRewardView { Error = アイテム 'Sword' がクエスト 'First Steps' とクエスト 'Forge a Sword' の報酬として重複しています。, Sheets = [GameItems.Items, GameItems.Quests] })
```

- 前半は Sdp のメッセージで、括弧 1 つが失敗したビュー 1 つです。ビューのクラス名のあとに `Error` と `Sheets` が表示されます。
- `Error` は、ビューがスローした例外のメッセージです。修正するデータを探しやすいように、何が間違っているかを、ビューがスローする例外のメッセージに書きます。
- `Sheets` はそのビューが読み取るシートで、`Excel ファイル名.シート名` の形で書かれています。ビューのクラスのコードに `tables.ItemTable` のように直接書いたテーブルのシートだけが表示されます。TableSet をほかのクラスのメソッドに渡し、そちらでテーブルを読み取ると、そのテーブルのシートは表示されません。
- `InnerExceptions` には、失敗したビューごとに例外が 1 つずつ入っています。ビューがスローした元の例外は、その例外の `InnerException` です。
- ビューのコンストラクターと `Validate` は、ロードするときにだけ実行されます。変更したデータを提出する前に失敗を見つけるには、実際の CSV をロードしてみるテストを用意します。方法は[ビルド パイプラインの構成方法](./05-build-pipeline.md)で説明します。

## 次に読むもの

- `LoadAsync` の段階と `Current` を使う方法は、[ロードと検索](./03-load.md)で説明します。
- ビューと `StaticDataManager` のすべてのメンバーは、[`StaticDataView`](../reference/classes/StaticDataView.md) と [`StaticDataManager`](../reference/classes/StaticDataManager.md) で説明します。
- ビューを DI コンテナーに登録して使う方法は、[DI コンテナーへの登録](./07-dependency-injection.md)で説明します。
- インデックスは [`UniqueIndex`](../reference/classes/UniqueIndex.md) で説明します。

---

[目次](../README.md)

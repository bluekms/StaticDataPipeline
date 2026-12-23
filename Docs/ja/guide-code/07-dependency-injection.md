<!-- source: Docs/ko/guide-code/07-dependency-injection.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# DI コンテナーへの登録

`GameStaticData` とテーブル、ビューを DI コンテナーに登録して使う方法を説明します。例は ASP.NET Core サーバーです。宣言してロードする方法はほかのプログラムと同じなので、[ロードと検索](./03-load.md)を先に読むことをお勧めします。

[ロードと検索](./03-load.md)では、1 つの処理の中で `Current` を 1 回だけ読むように説明しています。DI コンテナーではスコープ 1 つが 1 つの処理に当たり、ASP.NET Core サーバーでは要求ごとにスコープが 1 つ作られます。このドキュメントの登録に従えば、要求ごとに `Current` を 1 回だけ読むことになります。

## テーブルの登録

`GameStaticData` を `AddSingleton` で、TableSet とテーブルを `AddScoped` で登録します。`AddScoped` で登録したものは、要求ごとに 1 つずつ作られます。

```csharp
builder.Services.AddSingleton<GameStaticData>();

builder.Services.AddScoped<GameStaticData.TableSet>(
    provider => provider.GetRequiredService<GameStaticData>().Current);

builder.Services.AddScoped<ItemTable>(
    provider => provider.GetRequiredService<GameStaticData.TableSet>().ItemTable);

builder.Services.AddScoped<QuestTable>(
    provider => provider.GetRequiredService<GameStaticData.TableSet>().QuestTable);
```

- TableSet を `AddScoped` で登録したので、1 つの要求の中では `Current` を 1 回だけ読みます。要求の処理中にデータが再ロードされても、その要求が受け取ったテーブルはすべて同じ TableSet から取り出したものです。
- **テーブルは、`Current` からではなく `AddScoped` で登録した TableSet から取り出すように登録します**。テーブルごとに `Current` を直接読むように登録すると、1 つの要求の中で、再ロードの前に受け取ったテーブルとその後に受け取ったテーブルのデータが食い違います。
- 次の要求からは新しいデータを受け取ります。

## 最初のロード

要求を受け付ける前に 1 回ロードします。

```csharp
var app = builder.Build();

await app.Services.GetRequiredService<GameStaticData>().LoadAsync("./csv");

app.Run();
```

## テーブルを受け取るクラス

要求を処理するクラスは、`GameStaticData` の代わりに、必要なテーブルだけをコンストラクターで受け取ります。

```csharp
public sealed class QuestRewardService(ItemTable itemTable, QuestTable questTable)
{
    public int GetRewardPrice(int questId)
    {
        var quest = questTable.Get(questId);
        var reward = itemTable.Get(quest.RewardItemId);

        return reward.Price;
    }
}
```

```csharp
builder.Services.AddScoped<QuestRewardService>();
```

- テーブルを受け取るクラスも `AddScoped` で登録します。`AddSingleton` で登録したクラスがテーブルを受け取ると、最初に受け取ったテーブルを使い続けます。

## ビューをあわせて使う場合

[ビューの定義](./04-views.md)に従って ViewSet を用意すると、`Current` は TableSet ではなく、テーブルとビューの組になります。そのため、要求ごとにこの組を 1 つ受け取っておき、TableSet と ViewSet はその組から取り出すように登録します。

```csharp
builder.Services.AddSingleton<GameStaticData>();

builder.Services.AddScoped<GameStaticData.TableAndViewSet>(
    provider => provider.GetRequiredService<GameStaticData>().Current);

builder.Services.AddScoped<GameStaticData.TableSet>(
    provider => provider.GetRequiredService<GameStaticData.TableAndViewSet>().Tables);

builder.Services.AddScoped<GameStaticData.ViewSet>(
    provider => provider.GetRequiredService<GameStaticData.TableAndViewSet>().Views);

builder.Services.AddScoped<QuestRewardView>(
    provider => provider.GetRequiredService<GameStaticData.ViewSet>().QuestRewardView);
```

テーブルは、前と同じように TableSet から取り出すように登録します。要求を処理するクラスは、必要なビューだけをコンストラクターで受け取ります。

```csharp
public sealed class QuestRewardService(QuestRewardView questRewardView)
{
    public int GetRewardPrice(int questId)
    {
        return questRewardView.Get(questId).RewardItem.Price;
    }
}
```

- `GameStaticData.TableAndViewSet` は `Current` の型です。`StaticDataManager<TableSet, ViewSet>` で宣言されているので、別に宣言する必要はありません。
- **TableSet と ViewSet は、`Current` からではなく `AddScoped` で登録した組から取り出すように登録します**。2 つがそれぞれ `Current` を読むように登録すると、その間にデータが再ロードされたときに、1 つの要求が古いテーブルと新しいビューを一緒に受け取ります。
- ビューを受け取るクラスも `AddScoped` で登録します。`AddSingleton` で登録したクラスがビューを受け取ると、最初に受け取ったビューを使い続けます。

## 次に読むもの

- `LoadAsync` と `Current`、再ロードする方法は[ロードと検索](./03-load.md)で説明します。
- ビューを宣言して ViewSet に登録する方法は[ビューの定義](./04-views.md)で説明します。
- `StaticDataManager` のメンバーは [`StaticDataManager`](../reference/classes/StaticDataManager.md) で説明します。

---

[目次](../README.md)

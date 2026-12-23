<!-- source: Docs/ko/guide-code/07-dependency-injection.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# DI 容器註冊

本文件說明如何把 `GameStaticData`、資料表與檢視註冊到 DI 容器來使用。範例是 ASP.NET Core 伺服器。宣告與載入的方法和其他程式相同，建議先閱讀[載入與查詢](./03-load.md)。

[載入與查詢](./03-load.md)說明在一項工作中只讀取一次 `Current`。在 DI 容器中，一個作用域就是一項工作，而 ASP.NET Core 伺服器會為每個要求建立一個作用域。依照本文件的方式註冊，每個要求就只會讀取一次 `Current`。

## 資料表註冊

以 `AddSingleton` 註冊 `GameStaticData`，以 `AddScoped` 註冊 TableSet 與資料表。以 `AddScoped` 註冊的項目會為每個要求各建立一個。

```csharp
builder.Services.AddSingleton<GameStaticData>();

builder.Services.AddScoped<GameStaticData.TableSet>(
    provider => provider.GetRequiredService<GameStaticData>().Current);

builder.Services.AddScoped<ItemTable>(
    provider => provider.GetRequiredService<GameStaticData.TableSet>().ItemTable);

builder.Services.AddScoped<QuestTable>(
    provider => provider.GetRequiredService<GameStaticData.TableSet>().QuestTable);
```

- TableSet 以 `AddScoped` 註冊，因此在一個要求中只會讀取一次 `Current`。即使在處理要求的過程中資料重新載入，該要求取得的資料表也全部來自同一個 TableSet。
- **資料表要註冊成從以 `AddScoped` 註冊的 TableSet 取出，而不是從 `Current` 取出**。如果註冊成每個資料表各自直接讀取 `Current`，在一個要求中，重新載入之前取得的資料表與之後取得的資料表，資料會彼此不同。
- 從下一個要求起會取得新的資料。

## 首次載入

在接收要求之前載入一次。

```csharp
var app = builder.Build();

await app.Services.GetRequiredService<GameStaticData>().LoadAsync("./csv");

app.Run();
```

## 接收資料表的類別

處理要求的類別不接收 `GameStaticData`，只以建構函式接收需要的資料表。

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

- 接收資料表的類別也以 `AddScoped` 註冊。以 `AddSingleton` 註冊的類別如果接收資料表，會一直使用第一次取得的資料表。

## 同時使用檢視時

依照[定義檢視](./04-views.md)加入 ViewSet 之後，`Current` 就不是 TableSet，而是資料表與檢視的組合。因此要註冊成每個要求先取得一個這樣的組合，TableSet 與 ViewSet 再從這個組合取出。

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

資料表和前面一樣，註冊成從 TableSet 取出。處理要求的類別只以建構函式接收需要的檢視。

```csharp
public sealed class QuestRewardService(QuestRewardView questRewardView)
{
    public int GetRewardPrice(int questId)
    {
        return questRewardView.Get(questId).RewardItem.Price;
    }
}
```

- `GameStaticData.TableAndViewSet` 是 `Current` 的型別。這個型別已在 `StaticDataManager<TableSet, ViewSet>` 中宣告，不需要另外宣告。
- **TableSet 與 ViewSet 要註冊成從以 `AddScoped` 註冊的組合取出，而不是從 `Current` 取出**。如果註冊成兩者各自讀取 `Current`，在兩次讀取之間資料重新載入時，一個要求會同時取得舊的資料表與新的檢視。
- 接收檢視的類別也以 `AddScoped` 註冊。以 `AddSingleton` 註冊的類別如果接收檢視，會一直使用第一次取得的檢視。

## 接下來閱讀

- `LoadAsync` 與 `Current`，以及重新載入的方法在[載入與查詢](./03-load.md)中說明。
- 宣告檢視並註冊到 ViewSet 的方法在[定義檢視](./04-views.md)中說明。
- `StaticDataManager` 的成員在 [`StaticDataManager`](../reference/classes/StaticDataManager.md) 中說明。

---

[目錄](../README.md)

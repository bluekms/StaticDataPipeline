<!-- source: Docs/ko/guide-code/07-dependency-injection.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Registering with a DI container

This document explains how to register `GameStaticData`, tables, and views in a DI container and use them. The example is an ASP.NET Core server. You declare and load the data the same way as in other programs, so we recommend that you read [Load and lookup](./03-load.md) first.

[Load and lookup](./03-load.md) tells you to read `Current` only once within one task. In a DI container, one scope is one task, and an ASP.NET Core server creates one scope for each request. If you follow the registration in this document, `Current` is read only once for each request.

## Registering tables

Register `GameStaticData` with `AddSingleton`, and register the TableSet and the tables with `AddScoped`. Anything registered with `AddScoped` is created once for each request.

```csharp
builder.Services.AddSingleton<GameStaticData>();

builder.Services.AddScoped<GameStaticData.TableSet>(
    provider => provider.GetRequiredService<GameStaticData>().Current);

builder.Services.AddScoped<ItemTable>(
    provider => provider.GetRequiredService<GameStaticData.TableSet>().ItemTable);

builder.Services.AddScoped<QuestTable>(
    provider => provider.GetRequiredService<GameStaticData.TableSet>().QuestTable);
```

- Because the TableSet is registered with `AddScoped`, `Current` is read only once within one request. Even if the data is reloaded while a request is being handled, all the tables that the request received come from the same TableSet.
- **Register tables so that they come from the TableSet registered with `AddScoped`, not from `Current`.** If you register each table to read `Current` directly, then within one request a table received before a reload and a table received after it have different data.
- From the next request on, requests receive the new data.

## First load

Load once before the server accepts requests.

```csharp
var app = builder.Build();

await app.Services.GetRequiredService<GameStaticData>().LoadAsync("./csv");

app.Run();
```

## Classes that take tables

A class that handles requests takes only the tables it needs through its constructor, instead of `GameStaticData`.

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

- Register classes that take tables with `AddScoped` too. If a class registered with `AddSingleton` takes a table, it keeps using the table it received first.

## Using views together

If you add a ViewSet as described in [Defining views](./04-views.md), `Current` becomes a set of tables and views instead of a TableSet. So for each request, get this set once, and register the TableSet and the ViewSet so that they come from that set.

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

Register tables so that they come from the TableSet, as before. A class that handles requests takes only the views it needs through its constructor.

```csharp
public sealed class QuestRewardService(QuestRewardView questRewardView)
{
    public int GetRewardPrice(int questId)
    {
        return questRewardView.Get(questId).RewardItem.Price;
    }
}
```

- `GameStaticData.TableAndViewSet` is the type of `Current`. It is declared in `StaticDataManager<TableSet, ViewSet>`, so you do not declare it yourself.
- **Register the TableSet and the ViewSet so that they come from the set registered with `AddScoped`, not from `Current`.** If you register each of the two to read `Current`, and the data is reloaded between the two reads, one request receives old tables together with new views.
- Register classes that take views with `AddScoped` too. If a class registered with `AddSingleton` takes a view, it keeps using the view it received first.

## What to read next

- [Load and lookup](./03-load.md) explains `LoadAsync`, `Current`, and how to reload.
- [Defining views](./04-views.md) explains how to declare a view and register it in the ViewSet.
- [`StaticDataManager`](../reference/classes/StaticDataManager.md) explains the members of `StaticDataManager`.

---

[Contents](../README.md)

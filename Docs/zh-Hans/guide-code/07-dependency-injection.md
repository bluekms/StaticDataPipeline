<!-- source: Docs/ko/guide-code/07-dependency-injection.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 注册到 DI 容器

本文档说明如何把 `GameStaticData`、表和视图注册到 DI 容器中使用。示例是 ASP.NET Core 服务器。声明和加载的方法与其他程序相同，建议先阅读[加载和查询](./03-load.md)。

[加载和查询](./03-load.md)中说明了在一次处理内只应读取一次 `Current`。在 DI 容器中，一个作用域就是一次处理，而 ASP.NET Core 服务器会为每个请求创建一个作用域。按本文档的方式注册，每个请求就只读取一次 `Current`。

## 表的注册

用 `AddSingleton` 注册 `GameStaticData`，用 `AddScoped` 注册 TableSet 和表。用 `AddScoped` 注册的对象每个请求创建一个。

```csharp
builder.Services.AddSingleton<GameStaticData>();

builder.Services.AddScoped<GameStaticData.TableSet>(
    provider => provider.GetRequiredService<GameStaticData>().Current);

builder.Services.AddScoped<ItemTable>(
    provider => provider.GetRequiredService<GameStaticData.TableSet>().ItemTable);

builder.Services.AddScoped<QuestTable>(
    provider => provider.GetRequiredService<GameStaticData.TableSet>().QuestTable);
```

- TableSet 用 `AddScoped` 注册，所以一个请求内只读取一次 `Current`。即使处理请求的途中数据被重新加载，该请求拿到的表也全都来自同一个 TableSet。
- **表要注册成从用 `AddScoped` 注册的 TableSet 中取出，而不是从 `Current` 中取出**。如果注册成每个表都直接读取 `Current`，那么在一个请求内，重新加载之前拿到的表和之后拿到的表，数据会互不相同。
- 从下一个请求开始拿到的是新数据。

## 首次加载

在接收请求之前加载一次。

```csharp
var app = builder.Build();

await app.Services.GetRequiredService<GameStaticData>().LoadAsync("./csv");

app.Run();
```

## 接收表的类

处理请求的类不接收 `GameStaticData`，只通过构造函数接收需要的表。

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

- 接收表的类也用 `AddScoped` 注册。用 `AddSingleton` 注册的类如果接收表，就会一直使用第一次拿到的表。

## 同时使用视图时

按[定义视图](./04-views.md)添加 ViewSet 后，`Current` 不再是 TableSet，而是表和视图的组合。因此注册时要让每个请求先拿到一个这样的组合，TableSet 和 ViewSet 再从这个组合中取出。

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

表仍像前面那样注册成从 TableSet 中取出。处理请求的类只通过构造函数接收需要的视图。

```csharp
public sealed class QuestRewardService(QuestRewardView questRewardView)
{
    public int GetRewardPrice(int questId)
    {
        return questRewardView.Get(questId).RewardItem.Price;
    }
}
```

- `GameStaticData.TableAndViewSet` 是 `Current` 的类型。它已在 `StaticDataManager<TableSet, ViewSet>` 中声明，不需要另行声明。
- **TableSet 和 ViewSet 要注册成从用 `AddScoped` 注册的组合中取出，而不是从 `Current` 中取出**。如果注册成两者各自读取 `Current`，那么数据在两次读取之间被重新加载时，一个请求会同时拿到旧表和新视图。
- 接收视图的类也用 `AddScoped` 注册。用 `AddSingleton` 注册的类如果接收视图，就会一直使用第一次拿到的视图。

## 接下来阅读

- `LoadAsync` 和 `Current` 以及重新加载的方法在[加载和查询](./03-load.md)中说明。
- 视图的声明方法和在 ViewSet 中注册的方法在[定义视图](./04-views.md)中说明。
- `StaticDataManager` 的成员在 [`StaticDataManager`](../reference/classes/StaticDataManager.md) 中说明。

---

[目录](../README.md)

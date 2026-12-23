# DI 컨테이너 등록

`GameStaticData` 와 테이블, 뷰를 DI 컨테이너에 등록해 쓰는 방법을 설명합니다. 예는 ASP.NET Core 서버입니다. 선언하고 로드하는 방법은 다른 프로그램과 같으므로 [로드 및 조회](./03-load.md) 를 먼저 읽기를 권합니다.

[로드 및 조회](./03-load.md) 에서는 한 작업 안에서 `Current` 를 한 번만 읽으라고 설명합니다. DI 컨테이너에서는 스코프 하나가 한 작업이고, ASP.NET Core 서버에서는 요청마다 스코프가 하나 만들어집니다. 이 문서의 등록을 따르면 요청마다 `Current` 를 한 번만 읽습니다.

## 테이블 등록

`GameStaticData` 를 `AddSingleton` 으로, TableSet 과 테이블을 `AddScoped` 로 등록합니다. `AddScoped` 로 등록한 것은 요청마다 하나씩 만들어집니다.

```csharp
builder.Services.AddSingleton<GameStaticData>();

builder.Services.AddScoped<GameStaticData.TableSet>(
    provider => provider.GetRequiredService<GameStaticData>().Current);

builder.Services.AddScoped<ItemTable>(
    provider => provider.GetRequiredService<GameStaticData.TableSet>().ItemTable);

builder.Services.AddScoped<QuestTable>(
    provider => provider.GetRequiredService<GameStaticData.TableSet>().QuestTable);
```

- TableSet 을 `AddScoped` 로 등록했으므로 한 요청 안에서는 `Current` 를 한 번만 읽습니다. 요청을 처리하는 도중에 데이터가 다시 로드되어도 그 요청이 받은 테이블은 모두 같은 TableSet 에서 나온 것입니다.
- **테이블은 `Current` 가 아니라 `AddScoped` 로 등록한 TableSet 에서 꺼내도록 등록합니다.** 테이블마다 `Current` 를 직접 읽게 등록하면 한 요청 안에서 다시 로드되기 전에 받은 테이블과 그 뒤에 받은 테이블의 데이터가 서로 달라집니다.
- 다음 요청부터는 새 데이터를 받습니다.

## 처음 로드

요청을 받기 전에 한 번 로드합니다.

```csharp
var app = builder.Build();

await app.Services.GetRequiredService<GameStaticData>().LoadAsync("./csv");

app.Run();
```

## 테이블을 받는 클래스

요청을 처리하는 클래스는 `GameStaticData` 대신 필요한 테이블만 생성자로 받습니다.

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

- 테이블을 받는 클래스도 `AddScoped` 로 등록합니다. `AddSingleton` 으로 등록한 클래스가 테이블을 받으면 처음 받은 테이블을 계속 씁니다.

## 뷰를 함께 쓸 때

[뷰 정의](./04-views.md) 를 따라 ViewSet 을 두면 `Current` 가 TableSet 이 아니라 테이블과 뷰의 묶음이 됩니다. 그래서 요청마다 이 묶음을 하나 받아 두고 TableSet 과 ViewSet 은 그 묶음에서 꺼내도록 등록합니다.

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

테이블은 앞에서처럼 TableSet 에서 꺼내도록 등록합니다. 요청을 처리하는 클래스는 필요한 뷰만 생성자로 받습니다.

```csharp
public sealed class QuestRewardService(QuestRewardView questRewardView)
{
    public int GetRewardPrice(int questId)
    {
        return questRewardView.Get(questId).RewardItem.Price;
    }
}
```

- `GameStaticData.TableAndViewSet` 은 `Current` 의 타입입니다. `StaticDataManager<TableSet, ViewSet>` 에 선언되어 있어 따로 선언하지 않습니다.
- **TableSet 과 ViewSet 은 `Current` 가 아니라 `AddScoped` 로 등록한 묶음에서 꺼내도록 등록합니다.** 둘이 `Current` 를 각각 읽게 등록하면 그 사이에 데이터가 다시 로드되었을 때 한 요청이 예전 테이블과 새 뷰를 함께 받습니다.
- 뷰를 받는 클래스도 `AddScoped` 로 등록합니다. `AddSingleton` 으로 등록한 클래스가 뷰를 받으면 처음 받은 뷰를 계속 씁니다.

## 다음에 읽을 것

- `LoadAsync` 와 `Current`, 다시 로드하는 방법은 [로드 및 조회](./03-load.md) 에서 설명합니다.
- 뷰를 선언하고 ViewSet 에 등록하는 방법은 [뷰 정의](./04-views.md) 에서 설명합니다.
- `StaticDataManager` 의 멤버는 [`StaticDataManager`](../reference/classes/StaticDataManager.md) 에서 설명합니다.

---

[목차](../README.md)

# 로드 및 조회

추출한 CSV 를 프로그램에서 로드하고 테이블을 조회하는 방법을 설명합니다. 데이터를 다시 로드하는 방법과 로드가 실패했을 때 일어나는 일도 함께 다룹니다.

예제는 [시작하기](../01-getting-started.md) 의 `GameItems` 를 이어 씁니다.

## StaticDataManager 와 TableSet

로드는 `StaticDataManager<TableSet>` 을 상속한 타입이 맡습니다. 로드할 테이블은 **TableSet** 레코드의 파라미터로 적습니다.

```csharp
using Microsoft.Extensions.Logging;
using Sdp.Manager;

public sealed partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

선언이 아래 규칙에 맞지 않으면 프로젝트를 빌드할 때 오류가 납니다.

|규칙|어기면 나는 오류|
|-|-|
|`StaticDataManager` 를 상속한 타입은 `partial` 로 선언합니다|`SDP0219`|
|TableSet 은 record 로 선언하고 `partial` 을 붙입니다|record 가 아니면 `SDP0216`, `partial` 이 없으면 `SDP0202`|
|TableSet 의 테이블 파라미터에는 `?` 를 붙이지 않습니다. TableSet 에 적은 테이블은 언제나 모두 로드합니다|`SDP0231`|
|TableSet 과 테이블은 `StaticDataManager` 를 상속한 타입과 같은 프로젝트에 선언합니다|`SDP0216`, `SDP0217`|

생성자에 넘긴 `ILogger` 에는 로드에 걸린 시간이 남습니다. 남는 내용은 [로그](#로그) 에서 설명합니다.

## LoadAsync

`LoadAsync` 는 두 가지입니다.

|형태|쓰는 곳|
|-|-|
|`LoadAsync(string csvDir)`|CSV 폴더를 파일 경로로 읽을 수 있는 곳. 서버와 PC 프로그램이 여기에 듭니다|
|`LoadAsync(Func<string, Task<string>> readCsvAsync)`|파일 경로로 읽을 수 없는 곳. 유니티 안드로이드의 StreamingAssets 나 내려받은 데이터가 여기에 듭니다|

폴더 경로를 넘기면 그 폴더에서 테이블마다 `{파일}.{시트}.csv` 를 읽습니다.

```csharp
var staticData = new GameStaticData(logger);
await staticData.LoadAsync("./csv");
```

읽기 델리게이트는 CSV 파일 이름을 받아 그 파일의 내용을 돌려줍니다. Sdp 는 `GameItems.Items.csv` 같은 파일 이름만 넘기고 그 파일을 어디서 어떻게 읽을지는 델리게이트가 정합니다.

```csharp
await staticData.LoadAsync(fileName => File.ReadAllTextAsync(Path.Combine("./csv", fileName)));
```

- 델리게이트는 파일마다 한 번씩 호출됩니다.
- 호출은 모두 `LoadAsync` 를 부른 스레드에서 일어납니다. 읽은 뒤의 파싱과 검사는 그 스레드로 돌아오지 않고 실행됩니다.
- 유니티에서 쓰는 예는 [유니티에서 사용](./06-unity.md) 에서 설명합니다.

## 로드가 하는 일

`LoadAsync` 는 새 데이터를 모두 읽고 검사한 뒤에 `Current` 를 교체합니다.

```mermaid
flowchart LR
    Read["테이블마다 CSV 읽기와 검사"] --> Fk["외래 키 검사"]
    Fk --> Validate["Validate"]
    Validate --> Swap["Current 교체"]
    Read -->|실패| Keep["Current 는 그대로"]
    Fk -->|실패| Keep
    Validate -->|실패| Keep
```

|순서|하는 일|
|-|-|
|1|TableSet 의 테이블마다 CSV 를 읽어 레코드로 만듭니다. 타입, `[Range]`, `[RegularExpression]` 같은 컬럼의 조건과 `[Key]` 의 중복을 검사하고 테이블의 `Validate` 를 호출합니다|
|2|모든 테이블이 로드되면 `[ForeignKey]` 를 붙인 컬럼의 값이 가리키는 테이블에 있는지 검사합니다|
|3|`StaticDataManager` 를 상속한 타입에 `Validate` 를 재정의했다면 호출합니다|
|4|`Current` 를 새 TableSet 으로 교체하고 걸린 시간을 로그에 남깁니다|

- 1번 단계에서는 테이블을 하나씩 차례로 끝내지 않습니다. 모든 테이블의 읽기를 먼저 시작해 두고 한꺼번에 기다립니다.
- 한 테이블이 실패해도 나머지 테이블을 끝까지 로드합니다. 그래서 실패한 테이블이 여럿이면 오류도 한 번에 모두 볼 수 있습니다.
- 컬럼의 조건은 CSV 를 추출할 때와 로드할 때 둘 다 검사합니다. 추출한 뒤에 CSV 가 바뀌었더라도 잘못된 값은 로드에서 걸립니다.

외래 키를 선언하는 방법은 [테이블 사이의 참조 검증](./02-foreign-keys.md) 에서, 테이블의 `Validate` 는 [레코드와 테이블 추가](./01-record-and-table.md) 에서 설명합니다.

### 여러 테이블을 함께 보는 검증

여러 테이블을 함께 봐야 하는 규칙은 `StaticDataManager` 를 상속한 타입의 `Validate` 에 적습니다. 외래 키 검사까지 통과한 TableSet 을 받으므로 `[ForeignKey]` 를 붙인 컬럼의 값으로 다른 테이블의 레코드를 찾아도 됩니다. 아래는 가격이 0 인 아이템은 퀘스트 보상이 될 수 없다는 규칙의 예입니다. 이 프로젝트에서는 `RewardItemId` 에 `[ForeignKey("ItemTable", "Id")]` 를 붙여 두었습니다.

```csharp
public sealed partial class GameStaticData(ILogger<GameStaticData> logger)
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
                throw new InvalidOperationException($"퀘스트 {quest.Id} 의 보상 아이템 {reward.Id} 는 가격이 0 입니다.");
            }
        }
    }
}
```

규칙에 어긋나면 `Validate` 에서 예외를 던집니다. 던진 예외는 `LoadAsync` 를 호출한 곳으로 그대로 전달되고 `Current` 는 교체되지 않습니다.

## Current 로 조회

로드한 테이블은 `Current` 에서 꺼냅니다. **`Current` 는 한 번만 읽어 변수에 담고 그 변수에서 테이블을 꺼냅니다.**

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

`Current` 는 읽을 때마다 그 시점의 TableSet 을 돌려줍니다. 두 번 읽으면 그 사이에 데이터가 다시 로드되어 서로 다른 TableSet 을 받을 수 있습니다.

```csharp
// 두 줄 사이에 데이터가 다시 로드되면 questTable 은 이전 데이터, itemTable 은 새 데이터입니다.
var questTable = staticData.Current.QuestTable;
var itemTable = staticData.Current.ItemTable;
```

- `GameStaticData` 에 `ItemTable` 같은 프로퍼티를 따로 만들어 두지 않는 까닭도 같습니다. 프로퍼티를 두 번 읽으면 `Current` 를 두 번 읽게 됩니다.
- 한 번 받은 TableSet 과 그 안의 테이블, 레코드는 바뀌지 않습니다. 여러 스레드에서 동시에 읽어도 됩니다.
- 첫 로드가 끝나기 전의 `Current` 는 `null` 입니다. 로드가 끝났는지 알려 주는 프로퍼티는 따로 없으므로 첫 `LoadAsync` 가 끝난 뒤에 조회를 시작합니다.

뷰를 함께 선언한 프로젝트에서는 `Current` 가 `Current.Tables` 와 `Current.Views` 로 나뉩니다. [뷰 정의](./04-views.md) 에서 설명합니다.

## 다시 로드

데이터를 다시 로드하려면 `LoadAsync` 를 한 번 더 호출합니다. 폴더는 같아도 되고 달라도 됩니다.

```csharp
await staticData.LoadAsync("./csv");
```

- 새 데이터의 로드와 검사가 모두 끝난 뒤에 `Current` 를 교체합니다. 그때까지 `Current` 는 이전 데이터를 돌려주므로 조회를 멈출 필요가 없습니다.
- 이미 `Current` 를 받아 둔 코드는 이전 TableSet 을 끝까지 씁니다. 다음에 `Current` 를 읽을 때부터 새 데이터를 받습니다.
- **다시 로드하다 실패하면 `Current` 는 이전 데이터 그대로입니다.** 잘못된 데이터가 올라와도 프로그램은 마지막으로 성공한 데이터로 계속 동작합니다.
- 언제 다시 로드할지는 프로그램이 정합니다. Sdp 는 폴더가 바뀌었는지 살피지 않습니다.

`LoadAsync` 가 끝나기 전에 같은 객체의 `LoadAsync` 를 또 호출하면 나중 호출이 `InvalidOperationException` 으로 실패합니다. 먼저 시작한 로드는 그대로 진행됩니다.

```
LoadAsync가 이미 실행 중입니다. 동시 로드는 지원하지 않습니다.
```

## 실패했을 때

로드가 실패하면 `LoadAsync` 가 예외를 던집니다. 어느 단계에서 실패했는지에 따라 예외가 다릅니다.

|실패한 곳|예외|예외의 문구가 시작하는 말|
|-|-|-|
|테이블 로드|`AggregateException`|`하나 이상의 테이블 로드에 실패했습니다.`|
|외래 키 검사|`AggregateException`|`외래 키 검증에 실패했습니다.`|
|재정의한 `Validate`|`Validate` 에서 던진 예외|직접 적은 문구|

`AggregateException` 의 `Message` 는 위 문구 뒤에 안쪽 예외의 문구가 괄호로 붙은 모양입니다. 오류는 `InnerExceptions` 에 하나씩 들어 있습니다. 테이블 로드에서는 실패한 테이블마다 하나, 외래 키 검사에서는 가리키는 테이블에 없는 값마다 하나입니다. CSV 파일이 없는 테이블의 오류는 `FileNotFoundException` 입니다.

```csharp
try
{
    await staticData.LoadAsync("./csv");
}
catch (AggregateException error)
{
    foreach (var inner in error.InnerExceptions)
    {
        logger.LogError(inner, "{Message}", inner.Message);
    }
}
```

`Items` 시트의 `Price` 하나가 `2000000` 인 CSV 를 로드하면 이렇게 나옵니다.

```
'GameItems' Excel 파일의 'Items' 시트 (레코드 ItemRecord, CSV 3행): 'Price' 컬럼의 '2000000' 값은 '0'에서 '1000000' 사이여야 합니다.
```

- 오류는 CSV 파일이 아니라 고칠 곳인 Excel 파일과 시트를 가리킵니다. 행은 CSV 의 행 번호이고 헤더가 1행입니다.
- 한 테이블에서는 처음 만난 오류 하나만 알립니다. 한 시트의 오류를 모두 보려면 추출기를 실행합니다.
- **Sdp 는 실패를 로그에 남기지 않습니다.** 위 예처럼 호출한 곳에서 예외를 받아 로그에 남깁니다.
- 문구는 실행 환경의 표시 언어를 따릅니다. 이 문서의 예는 한글입니다.

오류 문구의 전체 목록은 [유효성 검사](../reference/validation.md) 에서 설명합니다.

## 로그

로드가 성공하면 생성자에 넘긴 `ILogger` 에 다음이 남습니다.

|레벨|문구|언제|
|-|-|-|
|`Information`|`LoadAsync 완료 (12ms)`|`Current` 를 교체한 뒤 한 번|
|`Trace`|`'ItemTable' 테이블 로드 완료 (3ms)`|테이블 하나를 로드할 때마다|
|`Trace`|`'QuestRewardView' 뷰 빌드 완료 (1ms)`|뷰 하나를 만들 때마다. 뷰를 선언한 프로젝트에서만 남습니다|

테이블마다 걸린 시간을 보려면 로그의 최소 레벨을 `Trace` 로 낮춥니다. 문구 안의 이름은 TableSet 과 ViewSet 의 파라미터 이름입니다.

## 서버에서 사용

ASP.NET Core 처럼 요청마다 범위가 있는 서버에서는 `GameStaticData` 를 싱글턴으로 등록하고 TableSet 과 테이블을 요청 범위로 등록합니다.

```csharp
builder.Services.AddSingleton<GameStaticData>();

builder.Services.AddScoped<GameStaticData.TableSet>(
    provider => provider.GetRequiredService<GameStaticData>().Current);

builder.Services.AddScoped<ItemTable>(
    provider => provider.GetRequiredService<GameStaticData.TableSet>().ItemTable);

builder.Services.AddScoped<QuestTable>(
    provider => provider.GetRequiredService<GameStaticData.TableSet>().QuestTable);
```

요청을 받기 전에 한 번 로드합니다.

```csharp
var app = builder.Build();

await app.Services.GetRequiredService<GameStaticData>().LoadAsync("./csv");

app.Run();
```

- TableSet 을 요청 범위로 등록했으므로 한 요청 안에서는 `Current` 를 한 번만 읽습니다. 요청을 처리하는 도중에 데이터가 다시 로드되어도 그 요청이 받은 테이블은 모두 같은 TableSet 에서 나온 것입니다.
- 요청을 처리하는 코드는 `GameStaticData` 대신 필요한 테이블만 생성자로 받습니다.
- 다음 요청부터는 새 데이터를 받습니다.

## 다음에 읽을 것

- 다른 테이블의 값을 가리키는 컬럼의 검사는 [테이블 사이의 참조 검증](./02-foreign-keys.md) 에서 설명합니다.
- 로드한 테이블로 조회용 자료구조를 미리 만들어 두는 방법은 [뷰 정의](./04-views.md) 에서 설명합니다.
- 파일 경로로 읽을 수 없는 환경에서 로드하는 예는 [유니티에서 사용](./06-unity.md) 에서 설명합니다.
- `StaticDataManager` 의 멤버는 [`StaticDataManager`](../reference/classes/StaticDataManager.md) 에서 설명합니다.
- 빌드할 때 나는 `SDPxxxx` 오류는 [진단 코드](../reference/diagnostics.md) 에서 설명합니다.

---

[목차](../README.md)

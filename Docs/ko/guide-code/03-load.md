# 로드 및 조회

추출한 CSV 를 프로그램에서 로드하고 테이블을 조회하는 방법을 설명합니다. 데이터를 다시 로드하는 방법과 로드가 실패했을 때 일어나는 일도 함께 다룹니다.

예제는 [시작하기](../01-getting-started.md) 의 `GameItems` 를 이어 씁니다.

## StaticDataManager 와 TableSet

로드는 `StaticDataManager<TableSet>` 을 상속한 타입이 맡습니다. 로드할 테이블은 **TableSet** 레코드의 파라미터로 적습니다.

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

선언이 아래 규칙에 맞지 않으면 프로젝트를 빌드할 때 오류가 납니다.

- `StaticDataManager` 를 상속한 타입은 `partial` 로 선언합니다.
- TableSet 은 record 로 선언하고 `partial` 을 붙입니다.
- TableSet 의 테이블 파라미터에는 `?` 를 붙이지 않습니다. TableSet 에 적은 테이블은 언제나 모두 로드합니다.
- TableSet 과 테이블은 `StaticDataManager` 를 상속한 타입과 같은 프로젝트에 선언합니다.

생성자에 넘긴 `ILogger` 에는 로드에 걸린 시간과 실패한 로드의 오류가 남습니다. 남는 내용은 [로그](#로그) 에서 설명합니다.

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

## 로드 순서

`LoadAsync` 는 새 데이터를 모두 읽고 검사한 뒤에 `Current` 를 원자적으로 교체합니다.

![로드 순서. 테이블마다 CSV 읽기와 검사, 외래 키 검사, StaticDataManager.Validate 를 차례로 통과하면 Current 를 교체합니다. 세 단계 가운데 하나라도 실패하면 Current 는 그대로 유지됩니다.](./images/load-flow.svg)

|순서|하는 일|
|-|-|
|1|TableSet 의 테이블마다 CSV 를 읽어 레코드로 만듭니다. 타입, `[Range]`, `[RegularExpression]` 같은 컬럼의 조건과 `[Key]` 의 중복을 검사하고 테이블의 `Validate` 를 호출합니다|
|2|모든 테이블이 로드되면 `[ForeignKey]` 와 `[SwitchForeignKey]` 를 붙인 컬럼의 값이 가리키는 테이블에 있는지 검사합니다|
|3|`StaticDataManager` 를 상속한 타입에 `Validate` 를 재정의했다면 호출합니다|
|4|`Current` 를 새 TableSet 으로 원자적으로 교체하고 걸린 시간을 로그에 남깁니다. 읽는 쪽은 이전 TableSet 과 새 TableSet 중 하나를 온전히 받습니다|

- 1번 단계는 테이블을 비동기로 동시에 로드합니다. 모든 테이블의 읽기를 먼저 시작해 두고 한꺼번에 기다리므로 한 테이블의 파일을 읽는 동안 다른 테이블의 로드가 멈추지 않습니다.
- 한 테이블이 실패해도 나머지 테이블을 끝까지 로드합니다. 그래서 실패한 테이블이 여럿이면 오류도 한 번에 모두 볼 수 있습니다.
- 컬럼의 조건은 CSV 를 추출할 때와 로드할 때 둘 다 검사합니다. 추출한 뒤에 CSV 가 바뀌었더라도 잘못된 값은 로드에서 걸립니다.

외래 키를 선언하는 방법은 [테이블 사이의 참조 검증](./02-foreign-keys.md) 에서, 테이블의 `Validate` 는 [레코드와 테이블 추가](./01-record-and-table.md) 에서 설명합니다.

### 여러 테이블을 함께 보는 검증

여러 테이블을 함께 봐야 하는 규칙은 `StaticDataManager` 를 상속한 타입의 `Validate` 에 적습니다. 외래 키 검사까지 통과한 TableSet 을 받으므로 `[ForeignKey]` 를 붙인 컬럼의 값으로 다른 테이블의 레코드를 찾아도 됩니다. 아래는 가격이 0 인 아이템은 퀘스트 보상이 될 수 없다는 규칙의 예입니다. 이 프로젝트에서는 `RewardItemId` 에 `[ForeignKey("ItemTable", "Id")]` 를 붙여 두었습니다.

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
                throw new InvalidOperationException($"퀘스트 {quest.Id} 의 보상 아이템 {reward.Id} 는 가격이 0 이라 보상으로 쓸 수 없습니다.");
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

`Current` 는 읽을 때마다 그 시점의 TableSet 을 돌려줍니다. 두 번 읽는 사이에 데이터가 다시 로드되었다면 서로 다른 TableSet 을 받게 됩니다.

```csharp
// 두 줄 사이에 데이터가 다시 로드되면 questTable 은 이전 데이터, itemTable 은 새 데이터입니다.
var questTable = staticData.Current.QuestTable;
var itemTable = staticData.Current.ItemTable;
```

![Current 를 한 번만 읽은 경우와 테이블마다 읽은 경우의 비교. 한 번만 읽으면 작업 A 는 그때 받은 TableSet 에서 QuestTable 과 ItemTable 을 꺼내므로, 처리하는 도중에 데이터가 다시 로드되어도 두 테이블이 모두 이전 데이터입니다. 다시 로드된 뒤에 시작한 작업 B 는 두 테이블 모두 새 데이터입니다. 테이블마다 읽으면 작업 A 는 다시 로드되기 전에 받은 QuestTable 은 이전 데이터, 그 뒤에 받은 ItemTable 은 새 데이터입니다.](./images/current-read-once.svg)

- `GameStaticData` 에 `ItemTable` 같은 프로퍼티를 따로 만들어 두지 않는 까닭도 같습니다. 프로퍼티를 두 번 읽으면 `Current` 를 두 번 읽게 됩니다.
- 한 번 받은 TableSet 과 그 안의 테이블, 레코드는 바뀌지 않습니다. 여러 스레드에서 동시에 읽어도 됩니다.
- 첫 로드가 끝나기 전의 `Current` 는 `null` 입니다. 로드가 끝났는지 알려 주는 프로퍼티는 따로 없으므로 첫 `LoadAsync` 가 끝난 뒤에 조회를 시작합니다.

뷰를 함께 선언한 프로젝트에서는 `Current` 가 `Current.Tables` 와 `Current.Views` 로 나뉩니다. [뷰 정의](./04-views.md) 에서 설명합니다.

## 다시 로드

데이터를 다시 로드하려면 `LoadAsync` 를 한 번 더 호출합니다.

```csharp
await staticData.LoadAsync("./csv");
```

- 새 데이터의 로드와 검사가 모두 끝난 뒤에 `Current` 를 교체합니다. 그때까지 `Current` 는 이전 데이터를 돌려주므로 서비스를 중단하지 않아도 됩니다.
- **다시 로드하다 실패하면 `Current` 는 이전 데이터 그대로입니다.** 잘못된 데이터가 올라와도 프로그램은 마지막으로 성공한 데이터로 계속 동작합니다.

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
    var messages = error.InnerExceptions
        .Select(inner => inner.Message)
        .ToList();
}
```

`messages` 는 화면이나 에디터 창에 보여 줄 문구입니다. `Items` 시트의 `Price` 하나가 `2000000` 인 CSV 를 로드하면 이 문구 하나가 들어 있습니다.

```
'GameItems' Excel 파일의 'Items' 시트 (레코드 ItemRecord, CSV 3행): 'Price' 컬럼의 '2000000' 값은 '0'에서 '1000000' 사이여야 합니다.
```

- 오류는 CSV 파일이 아니라 고칠 곳인 Excel 파일과 시트를 가리킵니다. 행은 CSV 의 행 번호이고 헤더가 1행입니다.
- `LoadAsync` 는 한 테이블에서 처음 만난 오류 하나만 알립니다. 추출기는 한 시트의 오류를 모두 보여 줍니다.
- **Sdp 는 실패한 로드의 오류를 생성자에 넘긴 `ILogger` 에 `Error` 로그 한 건으로 남깁니다.** 모양은 아래 [로그](#로그) 에서 설명합니다. 오류의 내용이 이미 로그에 있으므로 `catch` 에서 다시 로그에 남기지 않습니다.
- 오류 문구는 실행 환경의 표시 언어를 따릅니다. 이 문서의 예는 한글입니다.

로드할 때 하는 검사와 예외의 종류는 [유효성 검사](../reference/validation.md) 에서 설명합니다.

## 로그

로드하면 생성자에 넘긴 `ILogger` 에 다음이 남습니다.

|레벨|문구|시점|
|-|-|-|
|`Information`|`LoadAsync 완료 (12ms)`|`Current` 를 교체한 뒤 한 번|
|`Error`|`LoadAsync 실패 (12ms, 오류 2개)`|로드가 실패해 예외를 던지기 전에 한 번. 다음 줄부터 오류를 한 줄에 하나씩 적습니다|
|`Warning`|`LoadAsync 취소 (12ms)`|오류가 모두 취소(`OperationCanceledException`)일 때 `Error` 로그 대신 한 번. 오류는 적지 않습니다|
|`Trace`|`'ItemTable' 테이블 로드 완료 (3ms)`|테이블 하나를 로드할 때마다|
|`Trace`|`'QuestRewardView' 뷰 생성 완료 (1ms)`|뷰 하나를 생성할 때마다. 뷰를 선언한 프로젝트에서만 남습니다|

`Items` 시트의 `Price` 하나가 `2000000` 이고 `Heroes` 시트의 `Level` 하나가 `high` 인 CSV 를 로드하면 `Error` 로그 한 건이 이렇게 남습니다.

```
LoadAsync 실패 (12ms, 오류 2개)
'GameItems' Excel 파일의 'Items' 시트 (레코드 ItemRecord, CSV 3행): 'Price' 컬럼의 '2000000' 값은 '0'에서 '1000000' 사이여야 합니다.
'GameItems' Excel 파일의 'Heroes' 시트 (레코드 HeroRecord, CSV 3행): 'Level' 컬럼의 'high' 값을 int 타입으로 읽을 수 없습니다.
```

- 오류 한 줄은 예외의 `Message` 와 같습니다. `AggregateException` 이면 `InnerExceptions` 마다 한 줄이고 재정의한 `Validate` 에서 던진 예외도 그 문구가 한 줄로 남습니다.
- 오류가 여럿이어도 로거는 한 번만 호출합니다.
- 읽기 델리게이트가 취소되어 오류가 모두 `OperationCanceledException` 이면 `Error` 로그를 남기지 않고 `Warning` 으로 `LoadAsync 취소 (12ms)` 한 줄만 남깁니다. 취소와 다른 오류가 함께 있으면 `Error` 로그에 모두 적습니다.

테이블마다 걸린 시간을 보려면 로그의 최소 레벨을 `Trace` 로 낮춥니다. 문구 안의 이름은 TableSet 과 ViewSet 의 파라미터 이름입니다.

## 다음에 읽을 것

- 다른 테이블의 값을 가리키는 컬럼의 검사는 [테이블 사이의 참조 검증](./02-foreign-keys.md) 에서 설명합니다.
- 로드한 테이블로 조회용 자료구조를 미리 만들어 두는 방법은 [뷰 정의](./04-views.md) 에서 설명합니다.
- 파일 경로로 읽을 수 없는 환경에서 로드하는 예는 [유니티에서 사용](./06-unity.md) 에서 설명합니다.
- 테이블을 DI 컨테이너에 등록해 쓰는 방법은 [DI 컨테이너 등록](./07-dependency-injection.md) 에서 설명합니다.
- `StaticDataManager` 의 멤버는 [`StaticDataManager`](../reference/classes/StaticDataManager.md) 에서 설명합니다.
- 빌드할 때 나는 `SDPxxxx` 오류는 [진단 코드](../reference/diagnostics.md) 에서 설명합니다.

---

[목차](../README.md)

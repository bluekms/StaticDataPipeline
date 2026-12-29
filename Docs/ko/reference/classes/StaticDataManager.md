# `StaticDataManager`

CSV 를 로드하고 검사한 뒤 로드한 테이블을 `Current` 로 내주는 기반 클래스입니다. 프로젝트마다 이 클래스를 상속한 타입을 하나 선언합니다. 이 문서의 예에서는 `GameStaticData` 입니다.

## 선언

```csharp
namespace Sdp.Manager;

public abstract class StaticDataManager<TTableSet>
    where TTableSet : class

public abstract class StaticDataManager<TTableSet, TViewSet>
    where TTableSet : class
    where TViewSet : class
```

|타입 인자|뜻|
|-|-|
|`TTableSet`|로드할 테이블을 파라미터로 적은 TableSet 레코드입니다|
|`TViewSet`|생성할 뷰를 파라미터로 적은 ViewSet 레코드입니다. 뷰를 쓰는 프로젝트만 적습니다|

뷰가 없으면 타입 인자가 하나인 쪽을, 뷰가 있으면 둘인 쪽을 상속합니다.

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

## 멤버

아래 멤버는 두 클래스에 모두 있고 `Current` 의 타입만 다릅니다.

|멤버|설명|
|-|-|
|`public StaticDataManager(ILogger logger)`|로거를 받는 생성자입니다. 로드에 걸린 시간과 실패한 로드의 오류가 이 로거에 남습니다|
|`protected StaticDataManager()`|로거를 받지 않는 생성자입니다. 로그를 남기지 않습니다|
|`public Task LoadAsync(string csvDir)`|`csvDir` 폴더에서 테이블마다 `{파일}.{시트}.csv` 를 읽어 로드합니다|
|`public Task LoadAsync(Func<string, Task<string>> readCsvAsync)`|읽기 델리게이트로 로드합니다. 델리게이트는 CSV 파일 이름을 받아 그 파일의 내용을 돌려줍니다|
|`Current`|마지막으로 로드에 성공한 데이터입니다. 첫 로드가 끝나기 전에는 `null` 입니다|
|`protected virtual void Validate(TTableSet tableSet)`|재정의해 여러 테이블을 함께 봐야 하는 규칙을 검사합니다. 규칙을 어기면 예외를 던집니다|

`Current` 의 타입은 다음과 같습니다.

|상속한 클래스|`Current` 의 타입|테이블과 뷰를 꺼내는 방법|
|-|-|-|
|`StaticDataManager<TTableSet>`|`TTableSet`|`Current.ItemTable`|
|`StaticDataManager<TTableSet, TViewSet>`|`TableAndViewSet`|`Current.Tables.ItemTable`, `Current.Views.QuestRewardView`|

`TableAndViewSet` 은 `StaticDataManager<TTableSet, TViewSet>` 안에 선언된 레코드이고 `Tables` 와 `Views` 두 프로퍼티가 있습니다. 예제에서는 `GameStaticData.TableAndViewSet` 으로 적습니다.

## 예제

```csharp
var staticData = new GameStaticData(logger);
await staticData.LoadAsync("./csv");

var current = staticData.Current;

var sword = current.Tables.ItemTable.Get(2);
var reward = current.Views.QuestRewardView.Get(2);
```

읽기 델리게이트로 로드하는 예입니다.

```csharp
await staticData.LoadAsync(fileName => File.ReadAllTextAsync(Path.Combine("./csv", fileName)));
```

로거를 넘기지 않으려면 생성자를 적지 않습니다.

```csharp
public partial class GameStaticData : StaticDataManager<GameStaticData.TableSet>
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

```csharp
var staticData = new GameStaticData();
```

## 규칙

**선언**

- `StaticDataManager` 를 상속한 타입은 `partial` 로 선언합니다. 타입 인자에는 TableSet 과 ViewSet 타입을 직접 적습니다. 타입 파라미터를 넘길 수 없습니다.
- TableSet 과 ViewSet 은 `partial record` 로 선언하고 파라미터를 괄호 안에 적습니다. 파라미터에는 `?` 를 붙이지 않습니다.
- TableSet 의 파라미터는 `StaticDataTable` 을 상속한 타입이어야 하고 ViewSet 의 파라미터는 `StaticDataView` 를 상속한 타입이어야 합니다.
- TableSet, ViewSet, 테이블, 뷰는 `StaticDataManager` 를 상속한 타입과 같은 프로젝트에 선언합니다.
- ViewSet 하나는 TableSet 하나에만 대응합니다. TableSet 이 서로 다른 두 타입이 같은 ViewSet 을 쓸 수 없습니다.
- `LoadTableSetAsync`, `ValidateForeignKeys`, `BuildViewSet` 은 소스 제너레이터가 구현합니다.

**로드**

- `LoadAsync` 는 테이블 로드, 외래 키 검사, `Validate`, 뷰 생성을 차례로 통과한 뒤에 `Current` 를 교체합니다. 뷰 생성은 `StaticDataManager<TTableSet, TViewSet>` 에만 있습니다.
- 어느 단계에서든 실패하면 `LoadAsync` 가 예외를 던지고 `Current` 는 이전 데이터 그대로입니다. 테이블 로드, 외래 키 검사, `Validate` 의 예외는 [실패했을 때](../../guide-code/03-load.md#실패했을-때) 에서, 뷰 생성의 예외는 뷰 정의의 [실패했을 때](../../guide-code/04-views.md#실패했을-때) 에서 설명합니다.
- `Validate` 는 외래 키 검사까지 통과한 TableSet 을 받습니다. `Validate` 가 던진 예외는 `LoadAsync` 를 호출한 곳으로 그대로 전달됩니다.
- 다시 로드하려면 `LoadAsync` 를 한 번 더 호출합니다. `LoadAsync` 가 끝나기 전에 같은 객체의 `LoadAsync` 를 또 호출하면 나중 호출이 `InvalidOperationException` 으로 실패합니다.
- 읽기 델리게이트는 CSV 파일마다 한 번씩, 모두 `LoadAsync` 를 부른 스레드에서 호출됩니다.

**조회**

- 한 작업 안에서는 `Current` 를 한 번만 읽어 변수에 담고 그 변수에서 테이블과 뷰를 꺼냅니다. `Current` 는 읽을 때마다 그 시점의 데이터를 돌려줍니다.
- `Current` 에서 받은 TableSet, ViewSet 과 그 안의 테이블, 뷰, 레코드는 바뀌지 않습니다. 여러 스레드에서 동시에 읽어도 됩니다.
- 테이블과 뷰는 한 묶음으로 교체됩니다. `TableAndViewSet` 하나에 든 `Tables` 와 `Views` 는 언제나 같은 로드에서 나온 것입니다.

**로그**

- 로거에 남는 문구와 레벨은 [로그](../../guide-code/03-load.md#로그) 에서 설명합니다. 실패한 로드의 오류는 `Error` 로그 한 건으로 남고, 오류가 모두 취소이면 `Warning` 한 줄만 남습니다. `LoadAsync` 를 호출한 곳에서 다시 로그에 남기지 않습니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0219`|`StaticDataManager` 를 상속한 타입을 `partial` 로 선언하지 않았을 때|
|`SDP0218`|`StaticDataManager` 의 타입 인자로 타입 파라미터를 넘겼을 때|
|`SDP0202`, `SDP0301`|TableSet, ViewSet 을 `partial record` 로 선언하지 않았을 때|
|`SDP0216`, `SDP0306`|TableSet, ViewSet 이 이 프로젝트에 선언된 record 가 아닐 때|
|`SDP0006`|TableSet, ViewSet 에 괄호 안의 파라미터 선언이 없을 때|
|`SDP0213`, `SDP0305`|TableSet 의 파라미터가 테이블이 아닐 때, ViewSet 의 파라미터가 뷰가 아닐 때|
|`SDP0217`, `SDP0309`|파라미터로 적은 테이블, 뷰가 다른 프로젝트에 선언되어 있을 때|
|`SDP0231`, `SDP0302`|TableSet, ViewSet 의 파라미터에 `?` 를 붙였을 때|
|`SDP0307`|TableSet 이 서로 다른 두 타입이 같은 ViewSet 을 쓸 때|
|`SDP0308`|ViewSet 에 적은 뷰의 TableSet 이 `StaticDataManager` 의 TableSet 과 다를 때|
|`SDP0012`|`StaticDataManager` 를 상속한 타입, TableSet, ViewSet 이 제네릭 타입이거나 제네릭 타입 안에 선언되었을 때|
|`SDP0002`|이들을 감싸는 타입이 `partial` 이 아닐 때|

각 진단의 뜻과 고치는 방법은 [진단 코드](../diagnostics.md) 에서 설명합니다.

## 함께 읽을 것

- [로드 및 조회](../../guide-code/03-load.md): [LoadAsync](../../guide-code/03-load.md#loadasync), [로드 순서](../../guide-code/03-load.md#로드-순서), [Current 로 조회](../../guide-code/03-load.md#current-로-조회), [다시 로드](../../guide-code/03-load.md#다시-로드)
- [뷰 정의](../../guide-code/04-views.md#viewset-에-등록): ViewSet 에 등록, 뷰에서 조회
- [DI 컨테이너 등록](../../guide-code/07-dependency-injection.md): `Current`, TableSet, `TableAndViewSet` 을 스코프마다 한 번 읽도록 등록하는 방법
- [유니티에서 사용](../../guide-code/06-unity.md#4-csv-로드): 읽기 델리게이트로 로드하는 예
- [`StaticDataTable`](./StaticDataTable.md), [`StaticDataView`](./StaticDataView.md)
- [유효성 검사](../validation.md): 로드에서 하는 검사의 전체 목록

---

[목차](../../README.md)

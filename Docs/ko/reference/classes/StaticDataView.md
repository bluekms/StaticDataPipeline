# `StaticDataView`

테이블 여러 개를 엮거나 가공해 만든 조회용 자료를 담는 뷰의 기반 클래스입니다. 뷰는 데이터를 로드할 때마다 한 번 생성되고 프로그램은 생성된 뷰에서 조회만 합니다.

## 선언

```csharp
namespace Sdp.View;

public abstract class StaticDataView<TTableSet>
    where TTableSet : class
```

|타입 인자|뜻|
|-|-|
|`TTableSet`|뷰가 읽는 TableSet 입니다. 이 뷰를 ViewSet 에 적은 `StaticDataManager` 의 TableSet 과 같아야 합니다|

뷰는 `StaticDataView<TableSet>` 을 상속한 `partial class` 로 선언하고 TableSet 하나를 받는 생성자를 둡니다. 선언한 뷰는 ViewSet 의 파라미터로 적어야 생성됩니다.

## 멤버

|멤버|설명|
|-|-|
|`public StaticDataView(TTableSet tables)`|생성자입니다. 뷰의 생성자에서 받은 TableSet 을 넘깁니다|
|`protected TTableSet Tables { get; }`|생성자가 받은 TableSet 입니다|
|`protected virtual void Validate()`|재정의해 뷰를 생성한 뒤에 확인할 것을 검사합니다. 맞지 않으면 예외를 던집니다|

조회에 쓰는 메서드는 뷰에 직접 선언합니다.

## 예제

퀘스트와 보상 아이템을 엮은 뷰입니다.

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

```csharp
var current = staticData.Current;

var reward = current.Views.QuestRewardView.Get(2);
```

## 규칙

- 뷰는 `partial` 로 선언합니다. 다른 타입 안에 선언했다면 그 타입도 `partial` 이어야 합니다. 제네릭 타입으로 선언할 수 없고 제네릭 타입 안에 선언할 수도 없습니다.
- 생성자는 TableSet 하나를 받는 것 하나만 둡니다. 생성자가 둘 이상이거나 파라미터가 다르면 프로젝트 빌드가 오류로 멈춥니다.
- 뷰와 ViewSet 은 `StaticDataManager` 를 상속한 타입과 같은 프로젝트에 선언합니다.
- 뷰는 테이블 로드, 외래 키 검사, `StaticDataManager` 의 `Validate` 가 모두 끝난 뒤에 생성됩니다. 그래서 `[ForeignKey]` 를 붙인 컬럼의 값으로 다른 테이블의 레코드를 찾아도 됩니다.
- 뷰 하나를 생성할 때 생성자를 호출하고 바로 이어서 그 뷰의 `Validate` 를 호출합니다. 조회에 쓸 인덱스와 컬렉션은 생성자에서 모두 만들어 `readonly` 로 둡니다.
- 생성자나 `Validate` 가 예외를 던지면 로드가 실패하고 `Current` 는 바뀌지 않습니다. 뷰 하나가 실패해도 나머지 뷰를 끝까지 생성해 본 뒤 실패한 뷰의 예외를 `AggregateException` 하나에 모아 `LoadAsync` 에서 던집니다. 예외 문구의 모양은 [실패했을 때](../../guide-code/04-views.md#실패했을-때) 에서 설명합니다.
- `LoadAsync` 를 다시 호출하면 새 테이블로 뷰를 모두 새로 생성합니다. 뷰를 따로 갱신하는 코드는 필요하지 않습니다.
- 뷰의 생성자와 `Validate` 는 로드할 때만 실행됩니다. 추출기는 이 검사를 하지 않습니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0303`|뷰를 `partial` 로 선언하지 않았을 때|
|`SDP0304`|뷰에 TableSet 하나를 받는 단일 생성자가 없을 때|
|`SDP0308`|뷰의 TableSet 이 이 뷰를 ViewSet 에 적은 `StaticDataManager` 의 TableSet 과 다를 때|
|`SDP0305`|ViewSet 의 파라미터가 `StaticDataView` 를 상속한 타입이 아닐 때|
|`SDP0309`|ViewSet 에 적은 뷰가 다른 프로젝트에 선언되어 있을 때|
|`SDP0012`|뷰가 제네릭 타입이거나 제네릭 타입 안에 선언되었을 때|
|`SDP0002`|뷰를 감싸는 타입이 `partial` 이 아닐 때|

각 진단의 뜻과 고치는 방법은 [진단 코드](../diagnostics.md) 에서 설명합니다.

## 함께 읽을 것

- [뷰 정의](../../guide-code/04-views.md): [뷰 선언](../../guide-code/04-views.md#뷰-선언), [ViewSet 에 등록](../../guide-code/04-views.md#viewset-에-등록), [뷰에서 하는 검증](../../guide-code/04-views.md#뷰에서-하는-검증)
- [`StaticDataManager`](./StaticDataManager.md): ViewSet 과 `Current.Views`
- [`UniqueIndex`](./UniqueIndex.md), [`MultiIndex`](./MultiIndex.md): 뷰 안에 두는 인덱스
- [DI 컨테이너 등록](../../guide-code/07-dependency-injection.md#뷰를-함께-쓸-때): 뷰를 DI 컨테이너에 등록하는 방법

---

[목차](../../README.md)

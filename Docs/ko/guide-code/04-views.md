# 뷰 정의

테이블 여러 개를 엮거나 가공한 조회용 자료를 로드할 때 한 번 만들어 두고 쓰는 방법을 설명합니다. 이런 자료를 담는 클래스가 **뷰** 입니다.

## 뷰를 쓰는 경우

테이블은 시트 하나를 그대로 담습니다. 프로그램에서는 시트 여러 개를 엮은 결과가 자주 필요합니다.

- 퀘스트와 그 보상 아이템처럼 두 테이블을 엮은 결과를 자주 조회합니다.
- 아이템을 분류별로 묶은 목록처럼 한 테이블을 가공한 결과를 자주 조회합니다.
- 합계나 필터링처럼 같은 입력으로 같은 계산을 되풀이합니다.

이런 결과는 조회할 때마다 다시 계산하는 대신 `StaticDataView` 를 상속한 뷰에 담아 둡니다. Sdp 는 `LoadAsync` 에서 테이블을 모두 로드하고 검증한 뒤 뷰를 만듭니다. 그래서 뷰는 검증이 끝난 테이블만 읽습니다.

```mermaid
flowchart LR
    Load["테이블 로드"] --> Check["검증"]
    Check --> Build["뷰 생성"]
    Build --> Swap["Current 교체"]
```

## 예제의 레코드

[시작하기](../01-getting-started.md) 의 `GameItems` 를 이어서 씁니다. `QuestRecord` 의 `RewardItemId` 에는 `[ForeignKey]` 를 붙여 두었습니다. Sdp 는 로드할 때 보상 아이템이 `Items` 시트에 실제로 있는지를 검사합니다. `[ForeignKey]` 는 [테이블 사이의 참조 검증](./02-foreign-keys.md) 에서 설명합니다.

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

## 뷰 선언

뷰는 `StaticDataView<TableSet>` 을 상속하고 TableSet 하나를 받는 생성자를 둡니다. 조회에 쓸 자료는 생성자에서 모두 만듭니다.

퀘스트와 보상 아이템을 엮은 뷰입니다.

```csharp
using Sdp.Table;
using Sdp.View;

public sealed partial record QuestReward(QuestRecord Quest, ItemRecord RewardItem);

public sealed partial class QuestRewardView(GameStaticData.TableSet tables)
    : StaticDataView<GameStaticData.TableSet>(tables)
{
    private readonly UniqueIndex<QuestReward, int> byQuestId = Build(tables);

    public QuestReward Get(int questId)
    {
        return byQuestId.Get(questId);
    }

    private static UniqueIndex<QuestReward, int> Build(GameStaticData.TableSet tableSet)
    {
        var rewards = new List<QuestReward>();
        foreach (var quest in tableSet.QuestTable.Records)
        {
            var rewardItem = tableSet.ItemTable.Get(quest.RewardItemId);
            rewards.Add(new QuestReward(quest, rewardItem));
        }

        return new UniqueIndex<QuestReward, int>(rewards, reward => reward.Quest.Id);
    }
}
```

아이템을 분류별로 묶은 뷰입니다.

```csharp
public sealed partial class ItemsByCategoryView(GameStaticData.TableSet tables)
    : StaticDataView<GameStaticData.TableSet>(tables)
{
    private readonly MultiIndex<ItemRecord, ItemCategory> byCategory = new(tables.ItemTable.Records, item => item.Category);

    public IReadOnlyList<ItemRecord> Get(ItemCategory category)
    {
        return byCategory.Get(category);
    }
}
```

- **`partial`** 은 꼭 붙입니다. 소스 제너레이터가 TableSet 으로 뷰를 만드는 코드를 뷰에 덧붙입니다.
- **생성자는 TableSet 하나를 받는 것 하나만** 둡니다. 소스 제너레이터가 만든 코드가 이 생성자를 호출합니다.
- 타입 인자로 적는 TableSet 은 `GameStaticData` 의 TableSet 과 같아야 합니다.
- 뷰 안에는 다 만든 인덱스와 컬렉션만 `readonly` 로 둡니다. 로드한 뒤에 바뀌는 값은 두지 않습니다.
- `QuestReward` 는 뷰가 돌려주는 결과의 모양일 뿐입니다. 시트에서 읽는 레코드가 아니므로 `[StaticDataRecord]` 를 붙이지 않습니다.
- `UniqueIndex` 와 `MultiIndex` 는 [레코드와 테이블 추가](./01-record-and-table.md) 에서 설명합니다.

## ViewSet 에 등록

`GameStaticData` 가 만들 뷰는 **ViewSet** 레코드의 파라미터로 적습니다. ViewSet 은 TableSet 과 같은 모양입니다. 상속할 타입은 타입 인자가 둘인 `StaticDataManager<TableSet, ViewSet>` 으로 바꿉니다.

```csharp
using Microsoft.Extensions.Logging;
using Sdp.Manager;

public sealed partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);

    public sealed partial record ViewSet(
        QuestRewardView QuestRewardView,
        ItemsByCategoryView ItemsByCategoryView);
}
```

- ViewSet 도 `partial record` 로 선언합니다.
- ViewSet 의 파라미터는 nullable 로 선언하지 않습니다. 로드가 끝나면 모든 뷰가 만들어져 있습니다.
- 뷰와 ViewSet 은 `GameStaticData` 와 같은 프로젝트에 있어야 합니다.
- 뷰를 추가할 때는 뷰 클래스 하나와 ViewSet 의 파라미터 한 줄을 더합니다.
- 뷰가 필요하지 않은 프로젝트는 타입 인자가 하나인 `StaticDataManager<TableSet>` 을 그대로 씁니다.

## 뷰에서 조회

ViewSet 을 두면 `Current` 가 테이블과 뷰의 묶음으로 바뀝니다. 테이블은 `Current.Tables` 에서, 뷰는 `Current.Views` 에서 꺼냅니다.

```csharp
var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
await staticData.LoadAsync("./csv");

var current = staticData.Current;

var reward = current.Views.QuestRewardView.Get(2);
Console.WriteLine($"{reward.Quest.Title}: {reward.RewardItem.Name}");

foreach (var item in current.Views.ItemsByCategoryView.Get(ItemCategory.Weapon))
{
    Console.WriteLine($"{item.Id} {item.Name}");
}

Console.WriteLine(current.Tables.HeroTable.Records.Length);
```

```
Forge a Sword: Sword
2 Sword
2
```

- 타입 인자가 하나인 `StaticDataManager` 에서 옮겨 왔다면 `Current.ItemTable` 로 적었던 곳을 `Current.Tables.ItemTable` 로 고칩니다.
- 한 작업 안에서 테이블과 뷰를 함께 쓸 때는 위처럼 `Current` 를 변수에 한 번만 받아 그 안에서 꺼냅니다. 이유는 [로드 및 조회](./03-load.md) 에서 설명합니다.

## 다시 로드할 때

`LoadAsync` 를 다시 호출하면 Sdp 가 새 테이블을 로드하고 그 테이블로 뷰를 모두 새로 만듭니다. 뷰를 따로 갱신하는 코드는 필요하지 않습니다.

- 테이블과 뷰는 한 묶음으로 교체됩니다. 새 테이블과 예전 뷰가 섞여 보이는 순간은 없습니다.
- 로드, 검증, 뷰 생성이 모두 끝나기 전까지 `Current` 는 예전 묶음입니다.
- 어느 단계에서든 실패하면 `Current` 는 바뀌지 않습니다. 예전 데이터를 그대로 조회할 수 있습니다.

## 뷰에서 하는 검증

뷰를 만들고 나서 확인할 것이 있으면 `Validate` 를 재정의합니다. Sdp 는 뷰를 만든 직후에 그 뷰의 `Validate` 를 호출합니다. 확인한 내용이 맞지 않으면 `Validate` 에서 예외를 던집니다.

```csharp
public sealed partial class ItemsByCategoryView(GameStaticData.TableSet tables)
    : StaticDataView<GameStaticData.TableSet>(tables)
{
    private readonly MultiIndex<ItemRecord, ItemCategory> byCategory = new(tables.ItemTable.Records, item => item.Category);

    public IReadOnlyList<ItemRecord> Get(ItemCategory category)
    {
        return byCategory.Get(category);
    }

    protected override void Validate()
    {
        if (byCategory.Get(ItemCategory.Weapon).Count == 0)
        {
            throw new InvalidOperationException("Weapon 분류의 아이템이 없습니다.");
        }
    }
}
```

- 생성자가 받은 TableSet 은 뷰 안에서 `Tables` 프로퍼티로도 읽을 수 있습니다.
- 생성자에서 던진 예외와 `Validate` 에서 던진 예외는 똑같이 처리됩니다.

### 실패했을 때

뷰 하나가 실패해도 Sdp 는 나머지 뷰를 끝까지 만들어 봅니다. 그런 다음 실패한 뷰의 예외를 `AggregateException` 하나에 모아 `LoadAsync` 에서 던집니다. 오류를 하나 고치고 다시 실행했을 때 다른 뷰의 오류를 새로 만나는 일이 줄어듭니다.

`Items` 시트에서 `Weapon` 인 행을 모두 지우고 로드하면 예외의 `Message` 는 이렇습니다.

```
하나 이상의 뷰 빌드에 실패했습니다. (Weapon 분류의 아이템이 없습니다.)
```

- 앞부분은 Sdp 의 문구이고 괄호 안은 뷰가 던진 예외의 문구입니다. 각 뷰가 던진 예외는 `InnerExceptions` 에 들어 있습니다.
- 예외가 어느 뷰에서 났는지는 Sdp 가 덧붙이지 않습니다. 뷰가 던지는 예외 문구에 무엇이 잘못됐는지를 구체적으로 적습니다.
- 뷰의 생성자와 `Validate` 는 로드할 때만 실행됩니다. 바뀐 데이터를 올리기 전에 실패를 알아내려면 실제 CSV 를 로드해 보는 테스트를 둡니다. 방법은 [빌드 파이프라인 구성 방법](./05-build-pipeline.md) 에서 설명합니다.

## 빌드할 때 잡히는 실수

뷰와 ViewSet 의 선언이 잘못되면 프로젝트 빌드가 `SDP` 오류로 멈춥니다.

|진단|원인|고치는 방법|
|-|-|-|
|`SDP0301`|ViewSet 이 `partial record` 가 아닙니다|`partial record` 로 선언합니다|
|`SDP0302`|ViewSet 의 파라미터가 nullable 입니다|타입의 `?` 를 지웁니다|
|`SDP0303`|뷰가 `partial` 이 아닙니다|`partial` 을 붙입니다|
|`SDP0304`|뷰에 TableSet 하나를 받는 단일 생성자가 없습니다|TableSet 하나를 받는 생성자 하나만 둡니다|
|`SDP0305`|ViewSet 의 파라미터 타입이 `StaticDataView` 를 상속한 타입이 아닙니다|뷰 타입으로 고칩니다|
|`SDP0306`|ViewSet 이 record 가 아니거나 다른 프로젝트에 있습니다|이 프로젝트에 record 로 선언합니다|
|`SDP0307`|TableSet 이 서로 다른 `StaticDataManager` 들이 ViewSet 하나를 함께 씁니다|TableSet 마다 ViewSet 을 따로 둡니다|
|`SDP0308`|뷰의 타입 인자가 `StaticDataManager` 의 TableSet 과 다릅니다|뷰의 타입 인자를 그 TableSet 으로 고칩니다|
|`SDP0309`|뷰가 다른 프로젝트에 있습니다|이 프로젝트에 선언합니다|
|`SDP0006`|ViewSet 에 primary 생성자가 없습니다|뷰를 괄호 안의 파라미터로 적습니다|

`QuestRewardView` 에서 `partial` 을 빼고 빌드하면 이런 오류가 나옵니다.

```
error SDP0303: StaticDataView 를 상속한 'QuestRewardView' 뷰는 partial 로 선언해야 합니다
```

실제 출력에는 줄 앞에 파일 경로와 줄 번호가 붙습니다. 이 문서의 예에서는 뺐습니다.

뷰가 읽는 테이블을 TableSet 에서 빼면 그 뷰는 컴파일되지 않습니다. 테이블을 뺄 때는 그 테이블을 읽는 뷰의 코드와 ViewSet 의 파라미터도 함께 뺍니다.

## 다음에 읽을 것

- `LoadAsync` 의 단계와 `Current` 를 쓰는 방법은 [로드 및 조회](./03-load.md) 에서 설명합니다.
- 뷰와 `StaticDataManager` 의 모든 멤버는 [`StaticDataView`](../reference/classes/StaticDataView.md) 와 [`StaticDataManager`](../reference/classes/StaticDataManager.md) 에서 설명합니다.
- 인덱스는 [`UniqueIndex`](../reference/classes/UniqueIndex.md) 와 [`MultiIndex`](../reference/classes/MultiIndex.md) 에서 설명합니다.
- 각 진단의 뜻과 예는 [진단 코드](../reference/diagnostics.md) 에서 설명합니다.

---

[목차](../README.md)

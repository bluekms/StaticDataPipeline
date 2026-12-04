# 3.6 외래 키 (ForeignKey, SwitchForeignKey)

[3.5](./05-static-data-manager.md) 에서 카테고리 테이블과 아이템 테이블 두 개를 StaticDataManager 로 로드했지만, 두 테이블 사이의 참조는 검증하지 않았습니다. 이 챕터는 그 참조를 자동으로 검증하도록 만드는 방법을 다룹니다.

Sdp 는 두 종류의 외래 키 Attribute 를 제공합니다.

- `[ForeignKey]` — 한 컬럼이 항상 같은 타겟 테이블의 한 컬럼을 가리킬 때.
- `[SwitchForeignKey]` — 같은 컬럼이 다른 컬럼 값에 따라 가리키는 타겟이 달라질 때.

두 Attribute 모두 같은 흐름으로 처리됩니다. 선언의 구조는 빌드 시점에 소스 제너레이터가, 실제 참조 값은 `LoadAsync` 가 검증합니다.

## ForeignKey — 한 컬럼이 한 타겟을 가리킨다

[3.5](./05-static-data-manager.md) 예제의 `ItemRecord.CategoryId` 가 `CategoryTable` 의 `Id` 를 가리키도록 선언합니다.

```csharp
using Sdp.Attributes;

[StaticDataRecord("GameItems", "Categories")]
public sealed partial record CategoryRecord(
    int Id,
    string Name,
    bool IsConsumable);

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    int Id,
    string Name,
    [ForeignKey("CategoryTable", "Id")] int CategoryId,
    int Price);
```

두 인자의 의미는 다음과 같습니다.

- 첫 번째 인자 `"CategoryTable"` — **TableSet 의 파라미터 이름**.
- 두 번째 인자 `"Id"` — **그 테이블 레코드의 파라미터 이름**.

검증 시 `CategoryId` 가 타겟 테이블 안에 있는지 확인합니다.

선행 퀘스트처럼 같은 테이블의 키를 가리키는 외래 키도 그대로 쓸 수 있습니다.

```csharp
[NullString("")] [ForeignKey("QuestTable", "Id")] int? PrevQuestId
```

</br></br></br>

## 검증 단계

ForeignKey 검증은 두 단계로 나뉩니다.

1. **빌드 시점 — 소스 제너레이터가 레코드/TableSet 선언을 분석해 진단으로 보고**
   - `tableSetName` 이 실제 TableSet 파라미터에 존재하는가? (`SDP0205`)
   - `recordColumnName` 이 타겟 레코드의 파라미터에 존재하는가? (`SDP0206`)
   - 타겟이 `[SingleColumnCollection]` 으로 묶인 컬럼은 아닌가? (`SDP0207`)
   - 타겟 컬럼이 컬렉션 타입은 아닌가? (`SDP0214`)
   - 참조 컬럼과 타겟 컬럼의 타입이 같은가? (`SDP0211`) — nullable 은 비대칭이라 참조 컬럼이 `int?` 이고 타겟이 `int` 이면 허용되지만, 참조 컬럼이 `int` 이고 타겟이 `int?` 이면 거부된다. 기본 타입 참조 컬럼은 **같은 타입을 감싼 강타입 래퍼 키** (`int` 가 `record struct ItemId(int Value)` 인 `Id` 를 가리키는 경우) 도 가리킬 수 있고, 이때 로더는 타겟 키의 안쪽 값으로 비교한다 (한 컬럼이 키 타입이 다른 두 테이블을 가리킬 때 쓴다). 참조 컬럼이 `ImmutableArray<int>` 처럼 원소가 단일 값인 컬렉션이면 원소 타입으로 비교하고 로드 시 원소마다 검사한다 (nullable 원소의 `null` 은 건너뜀). 원소가 강타입 래퍼인 컬렉션 (`FrozenSet<ItemRecord.ItemId>`) 도 같다. Dictionary 나 원소가 일반 레코드인 컬렉션은 참조 컬럼이 될 수 없다.
   - 같은 파라미터에 `[ForeignKey]` 와 `[SwitchForeignKey]` 가 함께 붙어 있지 않은가? (`SDP0204`)
   - `[SwitchForeignKey]` 의 조건 컬럼이 같은 레코드 안에 존재하는가? (`SDP0209`) — 중첩 레코드 안에 붙였다면 그 중첩 레코드 안에서 찾는다.
   - 한 파라미터에 붙은 `[SwitchForeignKey]` 들이 모두 같은 조건 컬럼을 쓰는가? (`SDP0210`)
   - `[SwitchForeignKey]` 의 조건 컬럼이 단일 값 타입인가? (컬렉션 `SDP0224`, 강타입 래퍼 `SDP0227`)
   - `[SwitchForeignKey]` 의 `conditionValue` 가 조건 컬럼 타입의 값으로 해석되는가? (enum 멤버명·정수 `SDP0212`, 정수 `SDP0220`, bool `SDP0221`, char `SDP0222`, Guid `SDP0223`, 실수·날짜·시간 `SDP0228`)
   - `[SwitchForeignKey]` 의 같은 조건이 두 번 이상 등장하지 않는가? (`SDP0208`, 형식만 다른 같은 값은 `SDP0225`)
   - 강타입 래퍼의 안쪽 파라미터에 붙어 있지 않은가? (`SDP0229`)
   - `[Ignore]` 파라미터에 붙어 있지 않은가? (`SDP0230`) — 읽지 않는 컬럼은 검사할 값이 없다.

   위 검사는 테이블 레코드의 파라미터뿐 아니라 그 안에 중첩된 레코드의 파라미터에도 똑같이 적용된다 ([중첩 레코드 안의 외래 키](#nested-foreign-keys)).
2. **로드 시점 — `LoadAsync` 가 실제 값을 확인**
   - 실제 CSV 값이 타겟 테이블의 해당 컬럼 값 집합 안에 있는가? (`FkValueNotFound`)
   - `[SwitchForeignKey]` 의 조건 컬럼 값이 분기 조건 중 하나에 매칭되는가? (`SwitchFkConditionValueNotMatched`)

nullable 참조 컬럼이 `null` 인 행은 검사하지 않습니다. 참조할 값이 하나도 없으면 (행이 없거나 전부 `null`) 검사할 것이 없어 통과합니다.

빌드 시점 진단은 모두 오류라 그 자리에서 빌드가 멈춥니다. 로드 시점 실패는 모든 테이블의 실패를 모아 `AggregateException(TableSetLoaderHelper.ForeignKeyValidationFailedMessage, ...)` 로 한 번에 던집니다.

</br></br></br>

## 외래 키 오류를 머지 전에 잡으려면

위 표에서 보듯 **실제 참조 값이 존재하는지는 런타임 `LoadAsync` 에서만 검사** 됩니다. `ExcelColumnExtractor` 는 시트 하나씩 처리하므로 다른 시트의 값을 알지 못하고, 소스 제너레이터는 선언만 봅니다. 아무것도 하지 않으면 데이터 작업자가 잘못 적은 참조 ID 는 서버나 클라이언트를 실제로 띄울 때 처음 드러납니다.

그 시점을 앞당기는 방법은 하나입니다. **추출된 CSV 로 `LoadAsync` 를 한 번 돌리는 테스트** 를 두고 CI 에서 실행합니다.

```csharp
[Fact]
public async Task LoadAsync_WithExtractedCsv_Succeeds()
{
    var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);

    await staticData.LoadAsync("./csv");

    Assert.NotNull(staticData.Current.ItemTable);
}
```

- `./csv` 는 같은 CI 실행에서 추출기가 방금 만든 폴더를 가리키게 합니다. 추출 스텝 → 빌드 스텝 → 이 테스트 순서로 두면 Excel 변경과 레코드 변경 어느 쪽도 외래 키를 깨뜨린 채 머지되지 않습니다.
- 실패하면 `AggregateException.InnerExceptions` 에 어긋난 행이 하나씩 담기므로 (아래 절), 테스트 출력만으로 어느 시트의 어느 값을 고쳐야 하는지 알 수 있습니다.
- 이 테스트는 외래 키뿐 아니라 `Validate` 교차 검증과 뷰 빌드 ([3.7](./07-static-data-view.md)) 까지 함께 거칩니다. 런타임에서만 검사되는 것 전부가 한 번에 걸립니다.

</br></br></br>

## ForeignKey 가 어긋날 때

`Items` 시트에 존재하지 않는 `CategoryId=99` 인 행이 있다면 다음과 같이 떨어집니다.

```
AggregateException: 외래 키 검증에 실패했습니다.
  - 'GameItems' Excel 파일의 'Items' 시트: 'ItemRecord.CategoryId'의 '99' 값이 'CategoryTable.Id'에 없습니다.
```

기본 문구는 영어이고 (`Sdp/Resources/Messages.resx`), 위처럼 한글로 나오는 것은 `CultureInfo.CurrentUICulture` 가 `ko` 일 때입니다. 문구 앞에는 고칠 곳인 Excel 파일과 시트 이름이 붙습니다. 레코드에 `[Key]` 컬럼이 있으면 `'ItemRecord[Id=4].CategoryId'의 '99' 값` 처럼 키 값이 함께 표시되고, `[SwitchForeignKey]` 불일치는 문구 끝에 `('Kind' 컬럼의 값이 'Currency'일 때)` 가 붙습니다.

메시지에 적히는 값과 자리는 다음 규칙을 따릅니다.

|참조 컬럼|메시지 예|설명|
|-|-|-|
|`ImmutableArray<int>` (여러 셀)|`'HeroRecord[Id=1].SkillIds[1]'의 '9999' 값`|대괄호 숫자는 헤더 `SkillIds[1]` 의 그 번호|
|`[SingleColumnCollection]` 배열 (한 셀)|`'PartyRecord[Id=1].HeroIds[1]'의 '7' 값`|셀 안에서 구분자로 나눈 순서. 0 부터 센다|
|`FrozenSet<int>`|`'GachaRecord[Grade=SSR].PickupItemIds'의 '19999' 값`|Set 은 순서가 없어 번호를 적지 않는다|
|강타입 래퍼 컬럼 (`ItemId ItemId`)|`'ShopRecord[Id=3].ItemId'의 '19999' 값`|강타입 래퍼의 안쪽 값을 적는다|
|`bool` 조건의 `[SwitchForeignKey]`|`…('IsPremium' 컬럼의 값이 'true'일 때)`|선언에 적는 형식과 같이 소문자|

여러 행이 어긋나 있으면 `InnerExceptions` 에 하나씩 담깁니다. 배열은 어긋난 원소마다 한 줄입니다.

</br></br></br>

## 타겟이 여럿일 때

`[ForeignKey]` 는 한 파라미터에 하나만 붙일 수 있습니다. 둘 이상 붙이면 컴파일 오류 (`CS0579`) 입니다.

값이 가리키는 테이블이 행마다 다르면 어느 테이블인지 말해 주는 구분 컬럼을 두고 아래의 `[SwitchForeignKey]` 를 씁니다. "나열한 테이블 모두에 있어야 한다" 같은 그 밖의 조건은 테이블의 `Validate` 에 씁니다.

</br></br></br>

## SwitchForeignKey — 조건에 따라 가리키는 타겟이 달라진다

같은 컬럼 값이 **다른 컬럼의 값에 따라** 다른 테이블을 참조해야 할 때 `[SwitchForeignKey]` 를 씁니다. 예를 들어 보상 종류가 `Item` 일 때는 `ItemTable.Id` 를 가리키고, `Currency` 일 때는 `CurrencyTable.Id` 를 가리키도록 합니다.

```csharp
public enum RewardKind
{
    Item,
    Currency,
}

[StaticDataRecord("GameItems", "Rewards")]
public sealed partial record RewardRecord(
    int Id,
    RewardKind Kind,

    [SwitchForeignKey(nameof(Kind), "Item",     "ItemTable",     "Id")]
    [SwitchForeignKey(nameof(Kind), "Currency", "CurrencyTable", "Id")]
    int TargetId);
```

네 인자의 의미는 다음과 같습니다.

- `conditionColumnName` — 같은 레코드 안의 어떤 컬럼이 분기 조건인지.
- `conditionValue` — 그 컬럼이 어떤 값일 때 이 SwitchForeignKey 를 적용할지.
- `tableSetName` — 그 조건일 때 가리킬 TableSet 의 파라미터 이름.
- `recordColumnName` — 그 테이블 레코드의 파라미터 이름.

`conditionValue` 는 문자열로 적지만 조건 컬럼의 타입에 맞춰 해석됩니다.

|조건 컬럼 타입|`conditionValue` 표기|
|-|-|
|enum|멤버 이름 (`"Item"`) 또는 정수 리터럴 (`"1"`). `[Flags]` enum 이어도 같고, `"Read, Write"` 같은 조합은 받지 않는다 (여러 값을 가지는 컬럼은 `[SingleColumnCollection]` 컬렉션으로 선언한다)|
|정수 (`int`, `long` 등)|그 타입의 범위 안에 있는 숫자|
|`bool`|`"true"` / `"false"`|
|`char`|한 글자|
|`Guid`|`Guid.TryParse` 가 받는 어떤 형식이든 가능 (`{...}`, 대문자, 하이픈 없는 형식 등). 빌드·로드 모두 Guid 값으로 비교하므로 CSV 의 형식과 달라도 같은 Guid 면 매칭|
|`string`|그대로 비교|
|실수 (`float`, `double`, `decimal`)|숫자 형식. 값으로 비교하므로 `1.5` 와 `1.50` 은 같은 조건이고, 둘을 함께 쓰면 `SDP0225`|
|`DateTime` / `DateTimeOffset` / `DateOnly` / `TimeOnly`|조건 컬럼의 `[DateTimeFormat]` 과 같은 형식으로 적은 값|
|`TimeSpan`|조건 컬럼의 `[TimeSpanFormat]` 과 같은 형식으로 적은 값|
|강타입 래퍼 · 컬렉션|조건 컬럼으로 쓸 수 없음 (빌드 시 `SDP0227` / `SDP0224`)|

위 예제의 행별 검증 결과는 다음과 같이 정해집니다.

|Kind|TargetId|검사 대상|
|-|-|-|
|Item|10|ItemTable.Id 에 10 이 있어야 함|
|Currency|5|CurrencyTable.Id 에 5 가 있어야 함|

조건에 매칭되는 `SwitchForeignKey` 가 하나도 없으면 (`Kind` 가 `Item`, `Currency` 가 아닌 값이라면) 해당 행의 검증이 실패합니다.

같은 `(conditionColumnName, conditionValue)` 조합을 가진 `SwitchForeignKey` 를 한 레코드 안에 두 번 이상 붙이면 추출 단계와 빌드 시점 (`SDP0208`) 양쪽에서 거부됩니다. 같은 조건에 대한 타겟 테이블은 정확히 하나여야 하므로, 분기 표를 자기 자신과 충돌하게 작성한 경우 그 자리에서 잡습니다.

</br></br></br>

## 두 테이블에 걸친 SwitchForeignKey 예제

좀 더 현실적인 묶음으로 보겠습니다. 보상 시트는 종류와 타겟 ID 만 갖고, 종류에 따라 다른 데이터 테이블을 가리킵니다.

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    int Id,
    string Name,
    int Price);

[StaticDataRecord("GameItems", "Currencies")]
public sealed partial record CurrencyRecord(
    int Id,
    string Name);

[StaticDataRecord("GameItems", "Rewards")]
public sealed partial record RewardRecord(
    int Id,
    RewardKind Kind,

    [SwitchForeignKey(nameof(Kind), "Item",     "ItemTable",     "Id")]
    [SwitchForeignKey(nameof(Kind), "Currency", "CurrencyTable", "Id")]
    int TargetId,

    int Amount);

public sealed partial class ItemTable(ImmutableArray<ItemRecord> records)
    : StaticDataTable<ItemRecord>(records);

public sealed partial class CurrencyTable(ImmutableArray<CurrencyRecord> records)
    : StaticDataTable<CurrencyRecord>(records);

public sealed partial class RewardTable(ImmutableArray<RewardRecord> records)
    : StaticDataTable<RewardRecord>(records);

public sealed partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        CurrencyTable CurrencyTable,
        RewardTable RewardTable);
}
```

CSV 가 다음과 같다고 합시다.

`GameItems.Items.csv`
```
Id,Name,Price
1,Potion,100
2,Sword,5000
```

`GameItems.Currencies.csv`
```
Id,Name
1,Gold
2,Gem
```

`GameItems.Rewards.csv`
```
Id,Kind,TargetId,Amount
1,Item,1,10
2,Currency,1,500
3,Item,2,1
4,Currency,9,100
```

`Rewards` 의 4번 행 `Currency / TargetId=9` 는 `CurrencyTable.Id` 에 없으므로 검증이 실패합니다. 다른 세 행은 통과합니다.

</br></br></br>

<a id="nested-foreign-keys"></a>
## 중첩 레코드 안의 외래 키

`[ForeignKey]` 와 `[SwitchForeignKey]` 는 테이블 레코드의 파라미터뿐 아니라 **그 안에 중첩된 레코드의 파라미터** 에도 붙일 수 있습니다. 중첩 레코드 하나, 레코드를 원소로 하는 컬렉션, Dictionary 의 Value 레코드가 모두 대상이고 깊이 제한은 없습니다.

```csharp
public sealed record Drop(
    [ForeignKey("ItemTable", "Id")] int ItemId,
    decimal Rate);

[StaticDataRecord("GameItems", "Monsters")]
public sealed partial record MonsterRecord(
    [Key] int Id,
    string Name,
    [Length(3)] ImmutableArray<Drop> Drops);
```

`Drops[2].ItemId` 셀에 `ItemTable` 에 없는 `9999` 를 적으면 로드가 다음과 같이 실패합니다.

```
AggregateException: 외래 키 검증에 실패했습니다.
  - 'GameItems' Excel 파일의 'Monsters' 시트: 'MonsterRecord[Id=1001].Drops[2].ItemId'의 '9999' 값이 'ItemTable.Id'에 없습니다.
```

메시지의 경로는 중첩된 자리에 따라 다음과 같이 적힙니다.

|중첩된 자리|선언 예|경로 표기|
|-|-|-|
|레코드 하나|`Reward FirstKill`|`MonsterRecord[Id=1001].FirstKill.ItemId`|
|`ImmutableArray<record>`|`ImmutableArray<Drop> Drops`|`MonsterRecord[Id=1001].Drops[2].ItemId` — 대괄호 숫자는 헤더 `Drops[2]` 의 그 번호|
|`FrozenSet<record>`|`FrozenSet<Objective> Objectives`|`MonsterRecord[Id=1001].Objectives.TargetId` — Set 은 순서가 없어 번호를 적지 않는다|
|Dictionary 의 Value 레코드|`FrozenDictionary<int, LootSlot> Lootbox`|`MonsterRecord[Id=1001].Lootbox[Slot=5].ItemId` — Value 레코드의 `[Key]` 파라미터 이름과 값|

지켜야 할 규칙은 두 가지입니다.

- **`[SwitchForeignKey]` 의 조건 컬럼은 그 Attribute 가 붙은 레코드 안에 있어야 합니다.** 중첩 레코드 `Drop` 안에 붙였다면 조건 컬럼도 `Drop` 의 파라미터여야 하고, 바깥 `MonsterRecord` 의 컬럼은 가리킬 수 없습니다 (`SDP0209`).
- **강타입 래퍼의 안쪽 파라미터에는 붙일 수 없습니다** (`SDP0229`). 강타입 래퍼로 선언한 파라미터 앞에 붙입니다. [5.3 강타입 래퍼와 enum 키](../05-advanced/03-type-branding.md) 의 "Attribute 를 붙이는 위치" 를 참고하세요.

```csharp
public sealed record Drop(
    RewardKind Kind,
    [SwitchForeignKey(nameof(Kind), "Item",     "ItemTable",     "Id")]
    [SwitchForeignKey(nameof(Kind), "Currency", "CurrencyTable", "Id")]
    int TargetId);
```

nullable 중첩 레코드 (`Drop?`) 는 Sdp 가 지원하지 않는 선언이라 빌드가 거부하므로 그 안의 외래 키도 대상이 아닙니다.

</br></br></br>

## 정리

- `[ForeignKey(tableSet, column)]` — 단일 타겟. 한 파라미터에 하나만 붙인다.
- `[SwitchForeignKey(conditionColumn, conditionValue, tableSet, column)]` — 분기 타겟. 같은 파라미터에 여러 번 붙여 분기 표를 만든다.
- 두 Attribute 모두 중첩 레코드의 파라미터에도 붙일 수 있고, 어긋난 자리는 `Drops[2].ItemId` 같은 경로로 보고된다. `[SwitchForeignKey]` 의 조건 컬럼은 같은 레코드 안에서만 찾는다.
- 선언의 구조 (타겟 테이블·컬럼 존재, 타입 일치 — nullable 은 참조 컬럼 쪽에만 허용되고 컬렉션 참조는 원소 타입 기준, 조건 중복) 는 빌드 시점 진단으로, 실제 참조 값은 `LoadAsync` 에서 검증되며 (컬렉션 참조는 원소마다), 로드 시점 실패는 `AggregateException` 으로 한 번에 통보된다.

`[ForeignKey]` 와 `[SwitchForeignKey]` 자체의 Attribute 명세 (오사용 진단 등) 는 [5.2 Attribute 카탈로그](../05-advanced/02-attributes.md) 에 정리되어 있습니다.

---

[← 이전: 3.5 StaticDataManager 로 여러 테이블 관리](./05-static-data-manager.md) | [목차](../README.md) | [다음: 3.7 StaticDataView 사전 생성 뷰 →](./07-static-data-view.md)

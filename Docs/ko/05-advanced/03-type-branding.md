# 5.3 강타입 래퍼와 enum 키

강타입 래퍼 (strongly typed wrapper) 는 의미가 서로 다른 값들을 컴파일러가 구분하도록 값을 별도 타입으로 감싼 것입니다. ID 를 감쌀 때는 흔히 strongly typed ID 라고 부릅니다. 둘 다 `int` 인 `CharId` 와 `ItemId` 를 그대로 두면 컴파일러는 같은 타입으로 보고 잘못된 대입을 잡아 주지 못합니다. 별도 타입으로 감싸면 잘못된 대입이 빌드 시점에 차단됩니다.

Sdp 에서 ID 를 별개 타입으로 만드는 방법은 두 가지입니다. **두 방식은 대안 관계** 이며, 함께 쓰는 패턴이 아니라 상황에 따라 한쪽을 고르는 방식입니다.

---

## 방법 1 — 단일 기본 타입 파라미터 record struct

기본 타입을 record struct 한 겹으로 감싼 형태입니다.

```csharp
public record struct CharId(int Value);
public record struct ItemId(int Value);
```

같은 `int` 를 감싸도 record struct 타입이 다르므로 잘못된 대입이 컴파일 오류로 잡힙니다. `record struct` 대신 `record` (참조 타입) 로 선언해도 동일하게 동작합니다.

"값 없음" 이 필요한 자리에서는 강타입 래퍼에 `?` 를 붙이고 그 파라미터에 [`[NullString]`](./02-attributes.md#attr-nullstring) 을 붙입니다. 셀 값이 `[NullString]` 과 같으면 `null` 이고, 아니면 nullable 이 아닌 강타입 래퍼와 똑같이 읽습니다. 헤더도 같습니다.

```csharp
[NullString("")] [ForeignKey("QuestTable", "Id")] QuestId? PrevQuestId
[Length(2)] [NullString("")] ImmutableArray<ItemId?> Rewards
```

- 직접 파라미터와, 여러 컬럼으로 펼치는 `ImmutableArray<T>` / `FrozenSet<T>` 의 원소에 쓸 수 있습니다. Dictionary 의 키와 값에는 쓸 수 없습니다.
- [`[NullString]`](./02-attributes.md#attr-nullstring) 이 없으면 스캐너가 `NullStringAttributeRequiredForNullable` 예외를 발생시키고 빌드는 `SDP0004` 입니다.
- [`[ForeignKey]`](./02-attributes.md#attr-foreignkey) / [`[SwitchForeignKey]`](./02-attributes.md#attr-switchforeignkey) 는 값이 `null` 이면 검사를 건너뜁니다.
- [`[Key]`](./02-attributes.md#attr-key) 파라미터는 nullable 일 수 없습니다 (빌드 시 `SDP0022`).

강타입 래퍼의 내부 파라미터는 nullable 로 둘 수 없습니다. "값 없음" 은 값이 없을 수 있는 자리에서 강타입 래퍼에 `?` 를 붙여서만 표현합니다. 내부 파라미터가 nullable 이면 스캐너가 `SingleValueRecordInnerMustBeNonNullable` 예외를 발생시키고 빌드는 `SDP0021` 입니다.

```csharp
// 불가: 내부 파라미터가 nullable
public record struct OptionalCharId([NullString("")] int? Value);

// 대신 이렇게: 타입은 그대로 두고 쓰는 자리에 ? 를 붙입니다
public record struct CharId(int Value);
[NullString("")] CharId? Partner
```

```csharp
void GetItem(ItemId id) { ... }

var charId = new CharId(100);
GetItem(charId);   // 컴파일 오류 — CharId 를 ItemId 자리에 넣을 수 없음
```

### CSV 헤더 측면

`record struct CharId(int Value)` 처럼 파라미터가 단 하나이고 그 타입이 기본 타입이면, 헤더는 부모 컬럼 하나로 합쳐집니다. 데이터 작업자 입장에서는 평범한 정수 컬럼이고, C# 측에서만 강타입 래퍼로 받습니다.

```csharp
[StaticDataRecord("Game", "Heroes")]
public sealed partial record HeroRecord(
    [Key] CharId Id,
    string Name);
```

생성 헤더:

```
Id    Name
```

CSV 셀에 `100` 만 적으면 `new CharId(100)` 으로 매핑됩니다. 또한 [`[Key]`](./02-attributes.md#attr-key) 가 붙어 있으므로 `ExcelColumnExtractor` 가 추출 단계에서 이 컬럼의 값 중복을 함께 검사합니다. 이 중복 검사는 셀 문자열을 ordinal 비교하므로 `01` 과 `1` 을 서로 다른 키로 보고 통과시킵니다. 로드는 둘 다 `1` 로 읽은 뒤 키 중복 검사에서 실패합니다.

헤더는 축약형 `Id` 와 전체 확장형 `Id.Value` 를 추출기와 런타임 매퍼 모두 허용합니다. 표준 헤더 생성기는 축약형 `Id` 를 출력하고, 시트에 `Id.Value` 가 있어도 그대로 받습니다.

강타입 래퍼가 중첩 레코드 안에 있을 때는 **마지막 스칼라 세그먼트만** 축약할 수 있습니다. 예를 들어 `record Middle(Inner Inner)`, `record Inner(long Value)` 를 `Middle Middle` 파라미터로 쓰면 헤더는 `Middle.Inner` 또는 `Middle.Inner.Value` 두 가지만 유효하고, `Middle` 하나로 줄이면 로드에 실패합니다.

강타입 래퍼를 원소로 하는 컬렉션도 같습니다. 원소 하나가 컬럼 하나로 합쳐져 헤더는 `PickupItemIds[0]` 이 되고, `PickupItemIds[0].Value` 로 적어도 읽습니다. 같은 원소를 두 형태로 함께 적으면 추출에 실패합니다. Dictionary 의 값 레코드가 파라미터 하나 (키) 뿐일 때도 같아서, `FrozenDictionary<int, Tag>` 에 `record Tag([Key] int Id)` 를 쓰면 헤더는 `Tags[0]` 이고 `Tags[0].Id` 로 적어도 읽습니다.

```csharp
[StaticDataRecord("Rpg", "Gacha")]
public sealed partial record GachaRecord(
    [Key] int Id,
    [Length(2)] FrozenSet<ItemId> PickupItemIds);
```

생성 헤더:

```
Id    PickupItemIds[0]    PickupItemIds[1]
```

---

</br></br></br>

## 방법 2 — enum

enum 은 그 자체로 별개 타입이므로 다른 enum 이나 정수와 섞이지 않습니다.

```csharp
public enum SkillId
{
    Fireball = 1001,
    Heal = 1002,
    Lightning = 1003,
}
```

`[Key]` 로 쓴 enum 은 멤버에 정수 값을 명시해 두면, 그 값이 곧 CSV 셀에 적히는 값이 됩니다. CSV 셀에 `1001` 이라고 적혀 있고 enum 에 `Fireball = 1001` 로 정의돼 있으면, 매핑 결과는 `SkillId.Fireball` 이 됩니다. 데이터 작업자는 시트에 평범한 정수 `1001` 을 적고, C# 코드는 같은 행을 `SkillId.Fireball` 이라는 이름으로 다룰 수 있습니다 — 매직 넘버 `1001` 을 코드 곳곳에 흩뿌리지 않아도 됩니다. `[Key]` 가 아닌 enum 컬럼의 셀에는 멤버 이름 (`Fireball`) 을 적어야 추출을 통과합니다.

반대로 enum 에 이름이 없는 값, 예를 들어 셀에 `1004` 가 적혀 있는데 그 값에 대응하는 멤버가 없다면 `(SkillId)1004` 로 매핑됩니다. 자주 참조하는 ID 만 골라 enum 멤버로 이름을 붙이고, 나머지는 정수 값 그대로 두는 식으로 쓸 수 있습니다 (단, 이름 없는 값을 허용하려면 아래의 `[Key]` 위치에서 써야 합니다).

### `[Key]` enum 의 멤버 검사 생략

`[Key]` 로 사용된 enum 은 매핑 시 정의된 멤버인지 검사하지 않습니다. 즉 enum 멤버로 정의되지 않은 정수 값 (`1004`, `9999` 등) 도 받아들여 `(SkillId)1004` 로 매핑됩니다. 받는 값은 멤버 이름과 enum 의 기반 타입으로 읽히는 정수뿐입니다. 둘 다 아닌 값 (enum 에 없는 이름 `Meteor`, `1.5` 등) 은 추출에서 실패합니다.

이 동작 덕분에 enum 을 **닫힌 집합** 이 아닌 **ID 코드 공간** 으로 활용할 수 있습니다. 데이터 작업자가 새 스킬 ID 를 추가할 때마다 enum 멤버를 갱신할 필요 없이, 이미 알려진 일부 값만 명명해 두고 나머지는 데이터로 추가하면 됩니다.

```csharp
[StaticDataRecord("Game", "Skills")]
public sealed partial record SkillRecord(
    [Key] SkillId Id,   // (SkillId)9999 같은 미정의 값도 그대로 매핑
    string Name);
```

> `[Key]` 가 아닌 일반 enum 파라미터는 미정의 값을 거부합니다. 추출기는 enum 멤버 이름만 허용합니다 (정수 `1`, 대소문자가 다른 `fireball` 모두 추출 실패). 로드 시 생성된 매퍼는 멤버 이름과 멤버의 정수 값 문자열 (예: `1001`) 을 모두 받습니다. 대소문자는 구분합니다. enum 을 ID 타입으로 쓰려면 `[Key]` 위치에서 사용해야 합니다.

---

</br></br></br>

## 두 방식 비교

|관점|단일 파라미터 레코드|enum|
|-|-|-|
|선언 형태|`record struct CharId(int Value);`|`enum SkillId { ... }`|
|코드에서의 값 추출|`id.Value`|`(int)id`|
|알려진 값에 이름 부여|불가능 (값은 데이터에서만 옴)|enum 멤버로 자연스럽게 표현 (`SkillId.Fireball`)|
|새 ID 자유 추가|문제없음 (값은 임의 정수)|`[Key]` 일 때만 문제없음 (검사 생략)|
|적합한 상황|순수 ID, 코드에서 자주 생성, 전달|일부 ID 에 명명된 상수가 있고 나머지는 데이터로 추가|

---

</br></br></br>

## 외래 키와의 결합

강타입 래퍼는 `[ForeignKey]` 의 타겟으로 그대로 사용할 수 있습니다.

```csharp
public record struct CharId(int Value);

[StaticDataRecord("Game", "Heroes")]
public sealed partial record HeroRecord(
    [Key] CharId Id,
    string Name);

[StaticDataRecord("Game", "Quests")]
public sealed partial record QuestRecord(
    [Key] int Id,
    [ForeignKey("HeroTable", "Id")] CharId AssignedTo);
```

`AssignedTo` 가 `CharId` 타입이므로 다른 ID 와 섞일 일이 없고, 동시에 `HeroTable.Id` 컬럼에 실제 값이 존재하는지 로드 시점에 검증됩니다.

반대로 기본 타입 컬럼이 강타입 래퍼 키를 가리킬 수도 있습니다. `[SwitchForeignKey]` 로 한 컬럼이 키 타입이 서로 다른 두 테이블을 가리켜야 할 때처럼, 컬럼을 `int` 로 두면, 로더가 타겟 키의 안쪽 값 (`Id.Value`) 으로 비교합니다.

```csharp
// ItemId 와 CurrencyId 가 둘 다 int 를 감싼 강타입 래퍼여도 int 컬럼 하나로 둘을 가리킬 수 있습니다
RewardKind Kind,
[SwitchForeignKey(nameof(Kind), "Item", "ItemTable", "Id")]
[SwitchForeignKey(nameof(Kind), "Currency", "CurrencyTable", "Id")]
int RewardId
```

강타입 래퍼를 원소로 하는 컬렉션에도 `[ForeignKey]` 를 붙일 수 있습니다. 원소마다 검사합니다.

```csharp
[Length(2)] [ForeignKey("ItemTable", "Id")] FrozenSet<ItemRecord.ItemId> PickupItemIds
```

---

</br></br></br>

## Attribute 를 붙이는 위치

강타입 래퍼는 바깥 파라미터 (`CharId Id`) 와 내부 파라미터 (`int Value`) 두 자리가 있으므로, Attribute 가 어느 자리에 붙어야 하는지 구분해야 합니다.

|Attribute|붙이는 위치|잘못 붙였을 때|
|-|-|-|
|[`[NullString]`](./02-attributes.md#attr-nullstring)|바깥 파라미터 (`CharId? Id`). 강타입 래퍼에 `?` 를 붙였을 때만 붙입니다. 내부 파라미터는 nullable 일 수 없습니다 (`SDP0021`)|nullable 이 아닌 파라미터에 붙이면 빌드 시 `SDP0016`|
|[`[Range]`](./02-attributes.md#attr-range) (숫자 형태), [`[RegularExpression]`](./02-attributes.md#attr-regularexpression), [`[DateTimeFormat]`](./02-attributes.md#attr-datetimeformat), [`[TimeSpanFormat]`](./02-attributes.md#attr-timespanformat)|내부 파라미터 (`Value`)|바깥 파라미터에 붙이면 빌드 시 `SDP0016` (예: `레코드 'HeroRecord'의 파라미터 'Id': 'CharId' 타입에는 [Range] Attribute 를 붙일 수 없습니다`)|
|[`[Range]`](./02-attributes.md#attr-range) (`typeof` 형태)|내부 파라미터 (`Value`)|바깥 파라미터에 붙이면 빌드 시 `SDP0004`|
|`[Key]` 의 enum 멤버 검사 생략|내부 파라미터 (`Value`)|바깥 파라미터의 `[Key]` 만으로는 내부 enum 의 멤버 검사가 생략되지 않음|
|[`[Key]`](./02-attributes.md#attr-key) (추출기 중복 검사, Dictionary 의 키), [`[ForeignKey]`](./02-attributes.md#attr-foreignkey), [`[SwitchForeignKey]`](./02-attributes.md#attr-switchforeignkey), [`[ColumnName]`](./02-attributes.md#attr-columnname)|바깥 파라미터 (`Id`)|`[ForeignKey]`, `[SwitchForeignKey]` 를 내부 파라미터에 붙이면 빌드 시 `SDP0229` (예: `'ItemId' 타입은 강타입 래퍼라서 안쪽 파라미터 'Value'에 붙인 [ForeignKey] Attribute 는 검사되지 않습니다`). 나머지는 —|

값 검증·변환 Attribute 는 실제로 셀 값을 읽는 내부 파라미터에, 컬럼 단위 의미 (헤더 이름, 키, 외래 키) 를 갖는 Attribute 는 바깥 파라미터에 붙입니다.

외래 키는 "이 컬럼의 값이 저 테이블에 있어야 한다" 는 컬럼의 규칙이라 강타입 래퍼 자체에는 붙이지 않습니다. `SDP0229` 가 나면 내부 파라미터의 Attribute 를 지우고, 그 강타입 래퍼로 선언한 파라미터 중 검사가 필요한 곳 앞으로 옮깁니다.

```csharp
// 고치기 전: SDP0229
public record struct ItemId([ForeignKey("ItemTable", "Id")] int Value);
public sealed record Drop(ItemId Item, decimal Rate);

// 고친 뒤
public record struct ItemId(int Value);
public sealed record Drop([ForeignKey("ItemTable", "Id")] ItemId Item, decimal Rate);
```

```csharp
public record struct CharId([Range(1, 100_000)] int Value);

public record struct SkillKey([Key] SkillId Value);   // enum 멤버 검사 생략은 내부 [Key] 기준

[StaticDataRecord("Game", "Heroes")]
public sealed partial record HeroRecord(
    [Key] [ColumnName("HeroId")] CharId Id,
    [ForeignKey("SkillTable", "Id")] SkillKey MainSkill);   // SkillTable 의 Id 도 SkillKey 타입이어야 한다. 다르면 SDP0211
```

---

[← 이전: 5.2 Attribute 카탈로그](./02-attributes.md) | [목차](../README.md) | [다음: 5.4 유효성 검사 개요 →](./04-validation.md)

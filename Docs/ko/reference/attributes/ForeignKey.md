# `[ForeignKey]`

컬럼의 값이 다른 테이블의 컬럼에 실제로 있는지 로드할 때 검사하도록 선언하는 Attribute 입니다. 컬럼이 늘 같은 테이블을 가리킬 때 씁니다.

## 선언

```csharp
[ForeignKey(string tableSetName, string recordColumnName)]
```

레코드의 파라미터에 붙입니다. 중첩 레코드의 파라미터에도 붙일 수 있습니다.

|인자|뜻|
|-|-|
|`tableSetName`|가리키는 테이블. TableSet 의 파라미터 이름을 적습니다. 테이블의 타입 이름이 아닙니다|
|`recordColumnName`|그 테이블의 레코드에서 가리키는 파라미터의 이름|

## 예제

```csharp
[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    string Title,
    [ForeignKey("ItemTable", "Id")] int RewardItemId);
```

```csharp
public sealed partial record TableSet(
    ItemTable ItemTable,
    HeroTable HeroTable,
    QuestTable QuestTable);
```

`Quests` 시트의 `RewardItemId` 에 적은 값은 모두 `ItemTable` 의 `Id` 컬럼에 있어야 합니다.

## 가리킬 수 있는 대상

|대상|가리킬 수 있는가|
|-|-|
|같은 TableSet 에 있는 테이블의 단일 값 컬럼|가리킬 수 있습니다|
|`[Key]` 가 없는 컬럼|가리킬 수 있습니다|
|같은 테이블의 컬럼|가리킬 수 있습니다|
|컬렉션 컬럼|가리킬 수 없습니다|
|TableSet 에 없는 테이블|가리킬 수 없습니다|

두 컬럼의 타입은 같아야 합니다. 다음 경우만 타입이 달라도 됩니다.

|외래 키 컬럼|대상 컬럼|
|-|-|
|`int?`|`int`, `int?`|
|강타입 래퍼가 감싼 타입. 예: `int`|강타입 래퍼. 예: `ItemId(int Value)`|
|enum 의 기반 타입, `string`|enum 컬럼|

`int` 컬럼은 `int?` 컬럼을 가리킬 수 없습니다.

### 대상이 강타입 래퍼일 때

`ItemTable` 의 `Id` 를 `ItemId(int Value)` 로 선언했다면 외래 키 컬럼의 타입에 따라 다음과 같습니다.

|외래 키 컬럼의 타입|선언|가능 여부|
|-|-|-|
|같은 래퍼|`[ForeignKey("ItemTable", "Id")] ItemId RewardItemId`|가능|
|래퍼가 감싼 타입|`[ForeignKey("ItemTable", "Id")] int RewardItemId`|가능|
|다른 래퍼. 예: `QuestId(int Value)`|`[ForeignKey("ItemTable", "Id")] QuestId RewardItemId`|불가능|
|감싼 타입과 다른 타입|`[ForeignKey("ItemTable", "Id")] long RewardItemId`|불가능|

- 반대로 `ItemId` 컬럼으로 `int` 컬럼을 가리킬 수는 없습니다. 래퍼 타입의 컬럼은 같은 래퍼의 컬럼만 가리킵니다.
- 불가능한 선언은 프로젝트 빌드가 `SDP0211` 오류로 멈춥니다.

## 규칙

- 한 파라미터에 하나만 붙입니다.
- 한 파라미터에 `[SwitchForeignKey]` 와 함께 붙일 수 없습니다.
- nullable 컬럼은 값이 있는 행만 검사합니다.
- 컬렉션 컬럼에 붙이면 원소마다 검사합니다. 값이 없는 원소는 건너뜁니다.
- 강타입 래퍼의 안쪽 파라미터에는 붙일 수 없습니다. 그 래퍼 타입으로 선언한 파라미터에 붙입니다.
- `[Ignore]` 를 붙인 파라미터에는 붙일 수 없습니다.
- 선언이 맞는지는 프로젝트를 빌드할 때 검사하고, 값이 대상에 있는지는 `LoadAsync` 로 로드할 때 검사합니다. 추출기는 이 검사를 하지 않습니다.
- 값이 대상에 없으면 `LoadAsync` 가 `AggregateException` 을 던지고 `Current` 는 바뀌지 않습니다. 오류 문구의 예는 [검사하는 때와 실패했을 때](../../guide-code/02-foreign-keys.md#검사하는-때와-실패했을-때) 에 있습니다.
- 검사는 TableSet 에 넣은 테이블의 레코드에만 합니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0204`|한 파라미터에 `[ForeignKey]` 와 `[SwitchForeignKey]` 를 함께 붙였을 때|
|`SDP0205`|첫째 인자에 적은 이름이 TableSet 의 파라미터에 없을 때|
|`SDP0206`|둘째 인자에 적은 이름이 대상 레코드의 파라미터에 없을 때|
|`SDP0207`|대상 컬럼에 `[SingleColumnCollection]` 이 붙어 있을 때|
|`SDP0211`|외래 키 컬럼과 대상 컬럼의 타입이 맞지 않을 때. `int` 컬럼이 `int?` 컬럼을 가리킬 때도 나옵니다|
|`SDP0214`|대상 컬럼이 컬렉션 타입일 때|
|`SDP0229`|강타입 래퍼의 안쪽 파라미터에 붙였을 때|
|`SDP0230`|`[Ignore]` 를 붙인 파라미터에 붙였을 때|
|`SDP0233`|숫자 컬럼으로 가리킨 enum 컬럼에 값이 없는 멤버가 있을 때|

## 함께 읽을 것

- [테이블 사이의 참조 검증](../../guide-code/02-foreign-keys.md): nullable 컬럼, 컬렉션 컬럼, 중첩 레코드, enum 키를 가리키는 예제와 오류 문구
- [`[SwitchForeignKey]`](./SwitchForeignKey.md)
- [강타입 래퍼와 enum 키](../types/strongly-typed-wrappers.md)
- [진단 코드](../diagnostics.md)

---

[목차](../../README.md)

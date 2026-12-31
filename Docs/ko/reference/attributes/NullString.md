# `[NullString]`

값이 없을 수 있는 컬럼에서 값이 없다는 표시로 셀에 적는 글자를 정합니다. 셀의 값이 이 글자와 같으면 `null` 로 읽습니다.

## 선언

```csharp
[NullString(string nullString)]
```

파라미터에 붙입니다.

|인자|뜻|
|-|-|
|`nullString`|값이 없다는 표시. 빈 문자열(`""`)을 적으면 빈 셀이 표시가 됩니다|

## 예제

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    [NullString("-")] int? MaxStack,
    [NullString("")] string? Description);
```

|       | **A** | **B**  | **C**    | **D**       |
|-------|-------|--------|----------|-------------|
| **1** | Id    | Name   | MaxStack | Description |
| **2** | 1     | Potion | 99       | Heals 50 HP |
| **3** | 2     | Sword  | -        |             |

표시는 컬럼마다 따로 정합니다. 3행의 `MaxStack` 은 `-` 가 적혀 있어서, `Description` 은 셀이 비어 있어서 `null` 로 읽습니다.

컬렉션에 붙이면 표시와 같은 원소를 `null` 로 읽습니다. 무기의 빈 소켓을 `-` 로 적는 예입니다.

```csharp
[StaticDataRecord("GameItems", "Weapons")]
public sealed partial record WeaponRecord(
    [Key] int Id,
    string Name,
    [Length(3)][NullString("-")] ImmutableArray<int?> GemIds);
```

|       | **A** | **B** | **C**     | **D**     | **E**     |
|-------|-------|-------|-----------|-----------|-----------|
| **1** | Id    | Name  | GemIds[0] | GemIds[1] | GemIds[2] |
| **2** | 1     | Sword | 501       | -         | 502       |

`GemIds` 의 원소는 셋이고 둘째 원소가 `null` 입니다.

## 규칙

- nullable 파라미터에는 `[NullString]` 을 꼭 함께 붙입니다. 빠뜨리면 프로젝트 빌드가 오류로 멈춥니다.
- nullable 이 아닌 파라미터에는 붙일 수 없습니다.
- 컬렉션에는 원소가 nullable 일 때 붙입니다. `ImmutableArray<int?>` 와 `FrozenSet<int?>` 에는 꼭 붙이고 `ImmutableArray<int>` 에는 붙일 수 없습니다. 표시와 같은 원소를 `null` 로 읽습니다.
- `FrozenDictionary` 파라미터에는 붙일 수 없습니다.
- 강타입 래퍼는 `ItemId?` 처럼 nullable 로 선언하고 `[NullString]` 을 붙일 수 있습니다. 강타입 래퍼가 아닌 중첩 레코드 파라미터는 nullable 로 선언할 수 없습니다.
- 셀의 값이 표시와 글자 하나까지 같아야 합니다. 대소문자와 띄어쓰기를 구분합니다. 표시와 다른 값은 그 타입의 값으로 읽습니다. 그래서 표시가 `-` 인 숫자 컬럼의 셀을 비워 두면 추출과 로드가 실패합니다.
- 값이 없는 셀에는 `[Range]`, `[RegularExpression]`, 두 컬럼을 비교하는 Attribute 의 검사를 하지 않습니다.
- 이 규칙은 CSV 를 추출할 때와 데이터를 로드할 때 같습니다.

## 함께 읽을 것

- [레코드와 테이블 추가의 "컬럼에 조건 붙이기"](../../guide-code/01-record-and-table.md#컬럼에-조건-붙이기)
- [시트 작성의 "값이 없을 수 있는 컬럼"](../../guide-data/01-sheet.md#값이-없을-수-있는-컬럼)
- [단일 값](../types/single-values.md), [컬렉션](../types/collections.md), [강타입 래퍼와 enum 키](../types/strongly-typed-wrappers.md)
- [진단 코드](../diagnostics.md)

---

[목차](../../README.md)

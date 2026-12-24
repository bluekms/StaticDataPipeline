# 두 컬럼을 비교하는 Attribute

같은 행의 두 컬럼 값을 비교해 크기 관계를 검사합니다. 종료일이 시작일보다 뒤인지, 최솟값이 최댓값 이하인지 같은 규칙에 씁니다.

|Attribute|통과하는 조건|
|-|-|
|`[GreaterThan("Other")]`|이 컬럼의 값 > `Other` 컬럼의 값|
|`[GreaterThanOrEqual("Other")]`|이 컬럼의 값 >= `Other` 컬럼의 값|
|`[LessThan("Other")]`|이 컬럼의 값 < `Other` 컬럼의 값|
|`[LessThanOrEqual("Other")]`|이 컬럼의 값 <= `Other` 컬럼의 값|

## 선언

```csharp
[GreaterThan(string otherColumnName)]
[GreaterThanOrEqual(string otherColumnName)]
[LessThan(string otherColumnName)]
[LessThanOrEqual(string otherColumnName)]
```

파라미터에 붙입니다.

|인자|뜻|
|-|-|
|`otherColumnName`|비교할 컬럼. 같은 레코드에 있는 파라미터의 이름을 적습니다. `[ColumnName]` 으로 정한 헤더 이름이 아닙니다|

## 예제

```csharp
[StaticDataRecord("GameItems", "Events")]
public sealed partial record EventRecord(
    [Key] int Id,
    [DateTimeFormat("yyyy-MM-dd")] DateTime StartAt,
    [DateTimeFormat("yyyy-MM-dd")][GreaterThan(nameof(StartAt))] DateTime EndAt,
    [LessThanOrEqual(nameof(MaxLevel))] int MinLevel,
    int MaxLevel);
```

|       | **A** | **B**      | **C**      | **D**    | **E**    |
|-------|-------|------------|------------|----------|----------|
| **1** | Id    | StartAt    | EndAt      | MinLevel | MaxLevel |
| **2** | 1     | 2026-03-01 | 2026-03-15 | 10       | 10       |
| **3** | 2     | 2026-04-01 | 2026-04-01 | 20       | 30       |

2행은 통과합니다. 3행은 `EndAt` 이 `StartAt` 과 같아 `[GreaterThan]` 을 어깁니다.

## 규칙

- 숫자, `char`, enum, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan` 타입의 단일 값 파라미터에 붙일 수 있습니다. `string`, `bool`, `Guid`, 컬렉션, 중첩 레코드, 강타입 래퍼에는 붙일 수 없습니다.
- 두 파라미터의 타입이 같아야 합니다. 한쪽만 nullable 인 것은 괜찮습니다. `int?` 와 `int` 는 비교할 수 있습니다.
- 비교할 컬럼은 같은 레코드의 파라미터여야 합니다. 컬렉션 파라미터, `[Ignore]` 를 붙인 파라미터, 자기 자신은 가리킬 수 없습니다.
- 중첩 레코드의 파라미터에 붙이면 그 중첩 레코드 안의 파라미터끼리 비교합니다.
- enum 은 멤버의 숫자 값으로 비교합니다.
- 두 값 가운데 하나라도 없는 행은 검사하지 않습니다.
- 서로 다른 Attribute 를 한 파라미터에 함께 붙일 수 있습니다. 같은 Attribute 는 한 파라미터에 하나만 붙입니다.
- 같은 비교를 두 파라미터에 모두 붙이지 않습니다. `MinLevel` 에 `[LessThanOrEqual(nameof(MaxLevel))]` 을 붙였다면 `MaxLevel` 에 `[GreaterThanOrEqual(nameof(MinLevel))]` 을 붙일 필요가 없습니다. 둘 다 붙이면 프로젝트를 빌드할 때 경고가 나옵니다.
- 선언이 맞는지는 프로젝트를 빌드할 때 검사합니다. 값은 CSV 를 추출할 때와 데이터를 로드할 때 검사합니다. 어기는 행이 있으면 추출과 로드가 실패합니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0016`|비교할 수 없는 타입의 파라미터에 붙였을 때|
|`SDP0020`|인자에 `null` 을 적었을 때|
|`SDP0023`|가리키는 컬럼이 같은 레코드의 파라미터가 아닐 때|
|`SDP0024`|두 파라미터의 타입이 다를 때|
|`SDP0025`|가리키는 컬럼이 컬렉션이거나 `[Ignore]` 가 붙어 있을 때|
|`SDP0026`|자기 자신을 가리킬 때|
|`SDP0027`|같은 비교를 두 파라미터에 모두 붙였을 때. 경고입니다|

## 함께 읽을 것

- [`[Range]`](./Range.md): 컬럼 하나의 값을 정해진 경계와 비교합니다.
- [`[Interval]`](./Interval.md): 여러 행의 구간이 겹치거나 비는지 검사합니다.
- [레코드와 테이블 추가의 "테이블에서 하는 추가 검증"](../../guide-code/01-record-and-table.md#테이블에서-하는-추가-검증)
- [유효성 검사](../validation.md), [진단 코드](../diagnostics.md)

---

[목차](../../README.md)

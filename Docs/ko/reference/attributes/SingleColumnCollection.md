# `[SingleColumnCollection]`

컬렉션의 값을 한 셀에 구분자로 이어 적도록 정합니다. 붙이지 않은 컬렉션은 `Tags[0]`, `Tags[1]` 처럼 여러 셀에 나누어 적습니다.

## 선언

```csharp
[SingleColumnCollection(string separator = ",")]
```

파라미터에 붙입니다.

|인자|뜻|
|-|-|
|`separator`|값을 나누는 구분자. 적지 않으면 쉼표입니다. `" / "` 처럼 여러 글자로 정할 수도 있습니다|

## 예제

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    [SingleColumnCollection(",")] ImmutableArray<string> Tags);
```

|       | **A** | **B**  | **C**           |
|-------|-------|--------|-----------------|
| **1** | Id    | Name   | Tags            |
| **2** | 1     | Potion | heal,consumable |
| **3** | 2     | Sword  | melee, iron     |
| **4** | 3     | Shield |                 |

헤더는 파라미터 이름 하나입니다. 3행은 `melee` 와 `iron` 으로 읽고 4행은 원소가 0개입니다.

## 규칙

- `ImmutableArray<T>` 와 `FrozenSet<T>` 파라미터에 붙일 수 있습니다. 컬렉션이 아닌 파라미터와 `FrozenDictionary` 에는 붙일 수 없습니다.
- 원소는 숫자, 문자열, enum, 날짜와 시간처럼 셀의 글자에서 바로 읽는 타입이어야 합니다. 레코드가 원소인 컬렉션에는 붙일 수 없습니다. 다만 [강타입 래퍼](../types/strongly-typed-wrappers.md) 는 원소로 쓸 수 있습니다.
- 구분자로 나눈 값은 앞뒤 공백을 뺀 뒤 읽습니다.
- 비어 있거나 공백만 있는 셀은 원소가 0개입니다. 다만 원소가 nullable 이고 `[NullString("")]` 을 붙인 컬렉션은 빈 셀을 값이 없는 원소 하나로 읽습니다.
- 구분자는 빈 문자열일 수 없습니다.
- `[Length]` 를 함께 붙이면 구분자로 나눈 값의 개수를 검사합니다.
- `[Range]`, `[RegularExpression]`, `[NullString]`, `[ForeignKey]` 를 함께 붙이면 원소마다 적용합니다.
- `[SingleColumnCollection]` 을 붙인 컬럼은 외래 키의 대상이 될 수 없습니다.
- `FrozenSet<T>` 에서 같은 값을 두 번 적으면 추출과 로드가 실패합니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0004`|구분자가 빈 문자열이거나 원소가 강타입 래퍼가 아닌 레코드일 때|
|`SDP0009`|`FrozenDictionary` 에 붙였을 때|
|`SDP0016`|컬렉션이 아닌 파라미터에 붙였을 때|
|`SDP0020`|인자에 `null` 을 적었을 때|
|`SDP0207`|`[ForeignKey]` 나 `[SwitchForeignKey]` 가 `[SingleColumnCollection]` 을 붙인 컬럼을 가리킬 때|

## 함께 읽을 것

- [시트 작성의 "한 셀에 구분자로 이어 적기"](../../guide-data/01-sheet.md#한-셀에-구분자로-이어-적기)
- [컬렉션](../types/collections.md)
- [`[Length]`](./Length.md), [`[NullString]`](./NullString.md)
- [진단 코드](../diagnostics.md)

---

[목차](../../README.md)

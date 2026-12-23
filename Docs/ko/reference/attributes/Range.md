# `[Range]`

컬럼의 값이 최솟값과 최댓값 사이인지 검사합니다. 두 경계의 값도 범위에 들어갑니다.

## 선언

```csharp
[Range(int minimum, int maximum)]
[Range(double minimum, double maximum)]
[Range(Type type, string minimum, string maximum)]
```

파라미터에 붙입니다.

|형태|쓰는 타입|
|-|-|
|숫자 형태 `[Range(0, 100)]`, `[Range(0.0, 1.0)]`|숫자 타입|
|typeof 형태 `[Range(typeof(T), "min", "max")]`|`long`, `ulong`, `decimal`, `char`, `string`, enum, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan`|

typeof 형태의 첫 인자에는 파라미터의 타입을 적고 경계는 문자열로 적습니다. nullable 파라미터라면 `?` 를 뺀 타입을 적습니다.

## 예제

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    [Range(0, 1_000_000)] int Price,
    [Range(0.0, 1.0)] double DropRate,
    [Range(typeof(long), "0", "99999999999")] long MaxGold,
    [DateTimeFormat("yyyy-MM-dd")][Range(typeof(DateOnly), "2026-01-01", "2026-12-31")] DateOnly ReleaseDate);
```

`Price` 는 0 에서 1,000,000 사이여야 합니다. `0` 과 `1000000` 은 통과하고 `2000000` 은 실패합니다.

## 규칙

- `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `float`, `double` 파라미터에는 숫자 형태만 씁니다. typeof 형태로 적으면 프로젝트 빌드가 오류로 멈춥니다.
- `long`, `ulong`, `decimal` 파라미터에는 두 형태를 모두 쓸 수 있습니다. 숫자 형태의 인자는 `int` 나 `double` 이므로 그 범위나 정밀도를 넘는 경계는 typeof 형태로 적습니다.
- 숫자가 아닌 타입에는 typeof 형태만 씁니다.
- `bool`, `Guid`, 중첩 레코드, 강타입 래퍼 파라미터에는 붙일 수 없습니다.
- typeof 형태의 경계는 타입에 따라 다음과 같이 읽습니다.

|타입|경계를 적는 방법|비교|
|-|-|-|
|`long`, `ulong`, `decimal`|숫자|숫자의 크기|
|`char`|한 글자|문자 코드의 크기|
|`string`|문자열|문자 코드 순서(Ordinal)|
|enum|멤버 이름이나 숫자|멤버의 숫자 값|
|`DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`|같은 파라미터의 `[DateTimeFormat]` 형식으로 적은 값|날짜와 시각의 앞뒤|
|`TimeSpan`|같은 파라미터의 `[TimeSpanFormat]` 형식으로 적은 값|기간의 길이|

- 컬렉션에 붙이면 원소마다 검사합니다. 붙일 수 있는지는 원소의 타입으로 정합니다.
- nullable 파라미터에서 값이 없는 셀은 검사하지 않습니다.
- 경계가 맞는지는 프로젝트를 빌드할 때 검사합니다. 경계를 타입의 값으로 읽을 수 없거나 경계가 타입의 범위를 벗어나면 빌드가 오류로 멈춥니다. 최솟값이 최댓값보다 클 때도 멈추지만 `string` 과 enum 의 경계는 순서를 검사하지 않습니다.
- 셀의 값은 CSV 를 추출할 때와 데이터를 로드할 때 검사합니다. 범위를 벗어난 값이 있으면 추출과 로드가 실패합니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0004`|typeof 형태를 지원하지 않는 타입에 typeof 형태를 붙였을 때|
|`SDP0010`|경계를 파라미터 타입의 값으로 읽을 수 없거나 그 타입의 범위를 벗어날 때. 날짜와 시간의 경계가 형식 Attribute 와 맞지 않을 때도 나옵니다|
|`SDP0011`|숫자 형태로 적을 수 있는 타입에 typeof 형태를 썼을 때|
|`SDP0015`|최솟값이 최댓값보다 클 때. `string` 과 enum 의 경계는 검사하지 않습니다|
|`SDP0016`|숫자가 아닌 타입에 숫자 형태를 붙였을 때|

## 함께 읽을 것

- [레코드와 테이블 추가의 "컬럼에 조건 붙이기"](../../guide-code/01-record-and-table.md#컬럼에-조건-붙이기)
- [`[DateTimeFormat]`](./DateTimeFormat.md), [`[TimeSpanFormat]`](./TimeSpanFormat.md)
- [두 컬럼을 비교하는 Attribute](./comparison.md)
- [유효성 검사](../validation.md), [진단 코드](../diagnostics.md)

---

[목차](../../README.md)

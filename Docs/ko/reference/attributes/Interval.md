# `[Interval]`

시트의 행들이 시작과 끝으로 이루어진 구간일 때 구간끼리 겹치거나 사이가 비는지 검사하는 Attribute 입니다. 경험치 구간이나 기간이 있는 이벤트 시트에 씁니다.

## 선언

```csharp
[Interval(string startColumnName, string endColumnName)]
```

`[StaticDataRecord]` 를 붙인 레코드에 붙입니다. 레코드에 하나만 붙입니다.

|인자|뜻|
|-|-|
|`startColumnName`|구간의 시작인 파라미터의 이름|
|`endColumnName`|구간의 끝인 파라미터의 이름|
|`GroupBy`|이 파라미터의 값이 같은 행끼리만 검사합니다. 적지 않으면 모든 행을 함께 검사합니다|
|`EndInclusive`|끝 값이 구간에 들어가는지. 기본값은 `false`|
|`AllowGap`|구간 사이가 비어도 되는지. 기본값은 `true`|

`GroupBy`, `EndInclusive`, `AllowGap` 은 `EndInclusive = true` 처럼 이름을 붙여 적습니다.

## 예제

```csharp
[StaticDataRecord("GameItems", "LevelExp")]
[Interval(nameof(StartExp), nameof(EndExp), EndInclusive = true, AllowGap = false)]
public sealed partial record LevelExpRecord(
    [Key] int Level,
    long StartExp,
    long EndExp);
```

|       | **A** | **B**    | **C**  |
|-------|-------|----------|--------|
| **1** | Level | StartExp | EndExp |
| **2** | 1     | 0        | 99     |
| **3** | 2     | 100      | 299    |
| **4** | 3     | 300      | 599    |

3행의 `StartExp` 를 `99` 로 적으면 2행과 겹치고 `101` 로 적으면 사이가 빕니다. 둘 다 실패합니다.

## 규칙

행을 시작 값의 순서로 놓고 이웃한 두 행을 비교합니다. 시트의 행 순서는 상관없습니다.

|선언|겹친 것으로 보는 때|빈 것으로 보는 때 (`AllowGap = false`)|
|-|-|-|
|`EndInclusive = false`|다음 시작 < 앞의 끝|다음 시작 > 앞의 끝|
|`EndInclusive = true`|다음 시작 <= 앞의 끝|다음 시작이 앞의 끝 + 1 이 아닐 때|

- 한 행에서 시작이 끝보다 뒤이면 실패합니다. 시작과 끝이 같은 행은 통과합니다.
- 시작과 끝은 타입이 같아야 합니다. 쓸 수 있는 타입은 정수, 실수, `decimal`, `char`, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan`, enum 입니다.
- 시작은 nullable 일 수 없습니다. 끝은 nullable 이어도 됩니다. 끝에 값이 없는 행은 끝없이 이어지는 구간이므로 같은 묶음에서 그 뒤에 시작하는 행이 있으면 겹친 것으로 봅니다.
- 시작과 끝에 같은 파라미터를 적을 수 없습니다.
- `GroupBy` 에는 nullable 이 아닌 단일 값 파라미터를 적습니다. 강타입 래퍼도 됩니다.
- `EndInclusive = true` 와 `AllowGap = false` 는 시작과 끝이 정수 타입일 때만 함께 쓸 수 있습니다.
- 인자에는 파라미터 이름을 적습니다. `nameof` 로 적으면 이름을 바꿀 때 함께 바뀝니다.
- 선언이 맞는지는 프로젝트를 빌드할 때 검사하고, 값은 CSV 를 추출할 때와 데이터를 로드할 때 둘 다 검사합니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0028`|인자에 적은 이름이 그 레코드의 파라미터가 아니거나 그 파라미터에 `[Ignore]` 가 붙어 있을 때|
|`SDP0029`|시작과 끝의 타입이 다르거나 쓸 수 없는 타입일 때, 시작이 nullable 일 때|
|`SDP0030`|`GroupBy` 의 파라미터가 단일 값이 아니거나 nullable 일 때|
|`SDP0031`|정수가 아닌 타입에 `EndInclusive = true` 와 `AllowGap = false` 를 함께 썼을 때|
|`SDP0032`|시작과 끝에 같은 파라미터를 적었을 때|

## 함께 읽을 것

- [두 컬럼을 비교하는 Attribute](./comparison.md)
- [유효성 검사](../validation.md)
- [레코드와 테이블 추가의 테이블에서 하는 추가 검증](../../guide-code/01-record-and-table.md#테이블에서-하는-추가-검증)
- [진단 코드](../diagnostics.md)

---

[목차](../../README.md)

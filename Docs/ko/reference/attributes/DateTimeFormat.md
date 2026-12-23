# `[DateTimeFormat]`

날짜와 시각 컬럼의 값을 어떤 형식으로 적는지 정하는 Attribute 입니다. 날짜와 시각 타입의 파라미터에는 꼭 붙여야 합니다.

## 선언

```csharp
[DateTimeFormat(string format)]
```

레코드의 파라미터에 붙입니다.

|인자|뜻|
|-|-|
|`format`|.NET 의 [날짜와 시간 형식 문자열](https://learn.microsoft.com/dotnet/standard/base-types/custom-date-and-time-format-strings). 예: `yyyy-MM-dd`, `HH:mm`|

## 예제

```csharp
[StaticDataRecord("GameEvents", "Schedules")]
public sealed partial record ScheduleRecord(
    [Key] int Id,
    [DateTimeFormat("yyyy-MM-dd")] DateOnly Day,
    [DateTimeFormat("HH:mm")] TimeOnly OpenAt,
    [DateTimeFormat("yyyy-MM-dd HH:mm:ss")] DateTime StartAt);
```

|       | **A** | **B**      | **C**  | **D**               |
|-------|-------|------------|--------|---------------------|
| **1** | Id    | Day        | OpenAt | StartAt             |
| **2** | 1     | 2026-03-01 | 13:45  | 2026-03-01 10:30:00 |

## 규칙

- 붙일 수 있는 타입은 `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly` 와 이 타입들의 nullable, 그리고 원소가 이 타입인 `ImmutableArray`, `FrozenSet` 입니다. 날짜와 시각 타입이 아닌 단일 값이나 원소가 다른 타입인 `ImmutableArray`, `FrozenSet` 에 붙이면 프로젝트 빌드가 오류로 멈춥니다.
- 위 타입의 파라미터에 `[DateTimeFormat]` 이 없으면 프로젝트 빌드가 오류로 멈춥니다.
- 값은 적은 형식과 정확히 맞아야 합니다. 형식이 `yyyy-MM-dd` 이면 `2026-3-1`, `2026/03/01` 은 틀린 값입니다. 실행 환경의 지역 설정과 상관없이 같은 규칙으로 읽습니다.
- CSV 를 추출할 때와 데이터를 로드할 때 둘 다 검사합니다.
- Excel 의 날짜나 시간 서식으로 입력한 셀은 추출기가 이 형식으로 바꾸어 추출합니다. 형식이 담지 못하는 부분이 셀에 들어 있으면 추출이 실패합니다. 자세한 것은 [시트 작성의 날짜와 시각 셀](../../guide-data/01-sheet.md#날짜와-시각-셀) 에서 설명합니다.
- 컬렉션에 붙이면 모든 원소를 같은 형식으로 읽습니다.
- `FrozenDictionary` 파라미터에는 붙이지 않습니다. 형식은 값인 레코드의 날짜와 시각 파라미터에 붙입니다.
- `TimeSpan` 에는 [`[TimeSpanFormat]`](./TimeSpanFormat.md) 을 붙입니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0004`|날짜와 시각 타입의 파라미터에 `[DateTimeFormat]` 이 없을 때|
|`SDP0016`|날짜와 시각 타입이 아닌 단일 값이나 원소가 날짜와 시각 타입이 아닌 `ImmutableArray`, `FrozenSet` 에 `[DateTimeFormat]` 을 붙였을 때|

## 함께 읽을 것

- [시트 작성의 날짜와 시각 셀](../../guide-data/01-sheet.md#날짜와-시각-셀)
- [단일 값](../types/single-values.md)
- [`[TimeSpanFormat]`](./TimeSpanFormat.md)
- [진단 코드](../diagnostics.md)

---

[목차](../../README.md)

# `[TimeSpanFormat]`

`TimeSpan` 컬럼의 값을 어떤 형식으로 적는지 정합니다. 2시간 30분 같은 기간을 담는 컬럼에 씁니다.

## 선언

```csharp
[TimeSpanFormat(string format)]
```

파라미터에 붙입니다.

|인자|뜻|
|-|-|
|`format`|.NET 의 `TimeSpan` 형식 문자열. `"c"` 같은 표준 형식과 `@"hh\:mm"` 같은 사용자 지정 형식을 모두 쓸 수 있습니다|

형식 문자열의 문법은 [표준 TimeSpan 형식 문자열](https://learn.microsoft.com/ko-kr/dotnet/standard/base-types/standard-timespan-format-strings) 과 [사용자 지정 TimeSpan 형식 문자열](https://learn.microsoft.com/ko-kr/dotnet/standard/base-types/custom-timespan-format-strings) 에 있습니다.

## 예제

```csharp
[StaticDataRecord("GameItems", "Buffs")]
public sealed partial record BuffRecord(
    [Key] int Id,
    string Name,
    [TimeSpanFormat(@"hh\:mm")] TimeSpan Duration);
```

|       | **A** | **B**    | **C**    |
|-------|-------|----------|----------|
| **1** | Id    | Name     | Duration |
| **2** | 1     | Blessing | 02:30    |

`Duration` 은 2시간 30분으로 읽습니다.

## 규칙

- `TimeSpan` 과 `TimeSpan?` 파라미터, 원소가 `TimeSpan` 인 컬렉션에는 꼭 붙입니다. 빠뜨리면 프로젝트 빌드가 오류로 멈춥니다.
- `TimeSpan` 이 아닌 단일 값이나 원소가 `TimeSpan` 이 아닌 `ImmutableArray`, `FrozenSet` 에는 붙일 수 없습니다. 하루 가운데 한 때를 가리키는 `TimeOnly` 에는 `[DateTimeFormat]` 을 붙입니다.
- `FrozenDictionary` 파라미터에는 붙이지 않습니다. 형식은 값인 레코드의 `TimeSpan` 파라미터에 붙입니다.
- 셀의 값은 형식 그대로 적어야 합니다. 형식에 맞지 않는 값이 있으면 추출과 로드가 실패합니다.
- 시트에는 텍스트로 입력합니다. Excel 의 시간 서식으로 입력한 셀은 추출이 실패합니다.
- 같은 파라미터의 `[Range(typeof(TimeSpan), "min", "max")]` 경계와 이 컬럼을 조건 컬럼으로 쓰는 `[SwitchForeignKey]` 의 조건 값도 이 형식으로 적습니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0004`|`TimeSpan` 파라미터나 원소가 `TimeSpan` 인 컬렉션에 `[TimeSpanFormat]` 이 없을 때|
|`SDP0016`|`TimeSpan` 이 아닌 단일 값이나 원소가 `TimeSpan` 이 아닌 `ImmutableArray`, `FrozenSet` 에 붙였을 때|

## 함께 읽을 것

- [시트 작성의 "날짜와 시각 셀"](../../guide-data/01-sheet.md#날짜와-시각-셀)
- [`[DateTimeFormat]`](./DateTimeFormat.md), [`[Range]`](./Range.md)
- [단일 값](../types/single-values.md)
- [진단 코드](../diagnostics.md)

---

[목차](../../README.md)

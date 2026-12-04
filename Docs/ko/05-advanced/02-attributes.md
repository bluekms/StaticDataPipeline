# 5.2 Attribute 카탈로그

Sdp 가 제공하는 Attribute 를 사전순으로 정리합니다.

각 Attribute 의 검증 시점 표기 중 "**스캐너**" 는 `SchemaInfoScanner` (Roslyn 분석), "**빌드**" 는 레코드를 포함한 프로젝트를 컴파일할 때 동작하는 소스 제너레이터 진단 (`SDPxxxx`), "**추출**" 은 `ExcelColumnExtractor` 의 셀 값 검증 단계, "**로드**" 는 `StaticDataManager.LoadAsync` 런타임을 뜻합니다. 스캐너 항목에 적은 `ColumnNameContainsForbiddenCharacter` 같은 이름은 예외 타입이 아니라 문구의 키 (`SchemaInfoScanner/Resources/Messages.resx`) 입니다. 도구는 그 문구를 오류 로그로 출력하고 끝납니다.

## 목차

- [`[ColumnName]`](#attr-columnname)
- [`[CountRange]`](#attr-countrange)
- [`[DateTimeFormat]`](#attr-datetimeformat)
- [`[ForeignKey]`](#attr-foreignkey)
- [`[GreaterThan]` / `[GreaterThanOrEqual]`](#attr-comparison)
- [`[Ignore]`](#attr-ignore)
- [`[Interval]`](#attr-interval)
- [`[Key]`](#attr-key)
- [`[Length]`](#attr-length)
- [`[LessThan]` / `[LessThanOrEqual]`](#attr-comparison)
- [`[NoKeyIndex]`](#attr-nokeyindex)
- [`[NullString]`](#attr-nullstring)
- [`[Range]`](#attr-range)
- [`[RegularExpression]`](#attr-regularexpression)
- [`[SingleColumnCollection]`](#attr-singlecolumncollection)
- [`[StaticDataRecord]`](#attr-staticdatarecord)
- [`[SwitchForeignKey]`](#attr-switchforeignkey)
- [`[TimeSpanFormat]`](#attr-timespanformat)

---

<a id="attr-columnname"></a>
</br></br></br>

## `[ColumnName(name)]`

|항목|내용|
|-|-|
|대상|레코드 파라미터|
|인자|`name` — 헤더 이름|
|다중 허용|X|
|검증 룰|스캐너가 금지 문자 (`,` `"` `.` `[` `]` 줄바꿈) 포함 여부를 검사 — 포함하면 `ColumnNameContainsForbiddenCharacter` 예외를 발생. 그 외에는 헤더 이름을 결정·매칭하는 데만 사용 (스캐너의 `RecordFlattener`, 헤더 생성, CSV 매핑)|
|누락 시|파라미터 이름이 그대로 헤더 이름|

헤더 이름을 파라미터 이름과 다르게 쓰고 싶을 때 사용합니다. 컬렉션 파라미터에 붙이면 확장된 헤더의 **접두사** 가 됩니다.

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    int Id,
    [ColumnName("ItemName")] string Name,
    [ColumnName("Scores")]
    [Length(3)] ImmutableArray<int> ScoreList);
```

위 예제는 헤더가 `Id`, `ItemName`, `Scores[0]`, `Scores[1]`, `Scores[2]` 로 펼쳐집니다.

---

<a id="attr-countrange"></a>
</br></br></br>

## `[CountRange(minCount, maxCount)]`

|항목|내용|
|-|-|
|대상|`[SingleColumnCollection]` 가 붙은 컬렉션 파라미터|
|인자|`minCount` (≥ 0), `maxCount`|
|다중 허용|X|
|검증 시점|스캐너 (정합성), 빌드 (정합성), 추출 / 로드 (분할 개수)|
|`[SingleColumnCollection]` 누락|스캐너가 `CountRangeAttributeOnlyForSingleColumnCollection` 예외를 발생. 빌드 시 `SDP0007`|
|`[Length]` 와 함께 붙임|스캐너가 `CountRangeAndLengthMutuallyExclusive` 예외를 발생. 빌드 시 `SDP0005`|
|`minCount` 가 음수|스캐너가 `CountRangeMinMustBeNonNegative` 예외를 발생. 빌드 시 `SDP0019`. `minCount = 0` 은 빈 셀 (원소 0개) 을 허용한다는 뜻|
|`minCount > maxCount`|스캐너가 `CountRangeMinMustNotExceedMax` 예외를 발생. 빌드 시 `SDP0015`|

단일 컬럼 모드 컬렉션의 분할된 원소 개수가 `[minCount, maxCount]` 범위 안에 있어야 합니다. 분할 개수는 추출 단계와 런타임 로드 양쪽에서 검사합니다.

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    int Id,
    string Name,
    [SingleColumnCollection(",")][CountRange(1, 5)] ImmutableArray<string> Tags);
```

`Tags` 셀 값이 분할되어 `1` ~ `5` 개여야 합니다.

---

<a id="attr-datetimeformat"></a>
</br></br></br>

## `[DateTimeFormat(format)]`

|항목|내용|
|-|-|
|대상|`DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly` 타입 파라미터 (각 nullable 변형과 컬렉션 원소 포함)|
|인자|`format` — .NET 표준 날짜/시간 형식 문자열 ([표준](https://learn.microsoft.com/dotnet/standard/base-types/standard-date-and-time-format-strings), [사용자 지정](https://learn.microsoft.com/dotnet/standard/base-types/custom-date-and-time-format-strings))|
|다중 허용|X|
|검증 시점|스캐너 (존재 여부), 추출 (해당 타입의 `TryParseExact`), 로드 (해당 타입의 `TryParseExact`)|
|누락 시|스캐너가 `DateTimeFormatAttributeRequired` 예외를 발생. 빌드 시 `SDP0004`|
|오사용|위 네 타입이 아닌 파라미터에 붙이면 스캐너가 `DateTimeFormatAttributeNotApplicable` 예외를 발생. 빌드 시 `SDP0016`|

위 네 타입은 이 Attribute 없이는 사용할 수 없습니다. 추출 시 셀 값 검증과 런타임 매핑 모두 동일한 `format` 으로 `TryParseExact` 를 호출하므로, format 과 어긋난 형식은 양쪽에서 실패합니다.

```csharp
[StaticDataRecord("Events", "Schedules")]
public sealed partial record ScheduleRecord(
    int Id,
    string Title,
    [DateTimeFormat("yyyy-MM-dd")] DateTime StartAt,
    [DateTimeFormat("yyyy-MM-dd")] DateOnly Day,
    [DateTimeFormat("HH:mm")] TimeOnly OpenAt,
    [DateTimeFormat("yyyy-MM-dd HH:mm:ss zzz")] DateTimeOffset PublishedAt);
```

---

<a id="attr-foreignkey"></a>
</br></br></br>

## `[ForeignKey(tableSetName, recordColumnName)]`

|항목|내용|
|-|-|
|대상|레코드 파라미터. 테이블 레코드 안에 중첩된 레코드 (레코드 하나, 원소가 레코드인 컬렉션, Dictionary 의 Value) 의 파라미터 포함|
|인자|`tableSetName` — TableSet 의 파라미터 이름. `recordColumnName` — 타겟 레코드의 파라미터 이름.|
|다중 허용|X — 타겟이 여럿이면 구분 컬럼을 두고 `[SwitchForeignKey]` 를 쓴다|
|검증 시점|스캐너 (`[ForeignKey]`·`[SwitchForeignKey]` 를 함께 붙이는 것을 차단) + 빌드 (타겟 테이블·컬럼 존재, 타입 일치) + 로드 (참조 값 검증)|
|`[SwitchForeignKey]` 와 함께 붙임|스캐너는 `FkSwitchFkConflict`, 빌드는 `SDP0204` 로 거부|
|타겟이 TableSet 에 없음|빌드 시 `SDP0205`|
|타겟이 `[SingleColumnCollection]` 컬럼|빌드 시 `SDP0207`|
|타겟 컬럼명이 없음|빌드 시 `SDP0206`|
|타겟이 컬렉션 타입 컬럼 (`ImmutableArray`, `FrozenSet`, `FrozenDictionary`)|빌드 시 `SDP0214`|
|참조 컬럼과 타겟 컬럼의 타입이 다름. 참조 컬럼이 non-nullable 인데 타겟 컬럼이 nullable 인 경우도 포함|빌드 시 `SDP0211`|
|참조 컬럼이 컬렉션 (`ImmutableArray`·`FrozenSet`, 원소가 단일 값)|허용 — 원소마다 검사하고 nullable 원소의 `null` 은 건너뜀. 원소 타입이 타겟과 다르거나 Dictionary·레코드 원소 컬렉션이면 `SDP0211`|
|강타입 래퍼의 안쪽 파라미터에 붙임|빌드 시 `SDP0229`. 강타입 래퍼로 선언한 파라미터 앞에 붙인다|
|`[Ignore]` 파라미터에 붙임|빌드 시 `SDP0230`. 읽지 않는 컬럼은 검사할 값이 없다|
|값 검증 실패|`AggregateException(FkValidationFailed, ...)` 내부에 `FkValueNotFound` 예외를 발생|

로드 단계 예외는 단독으로 던져지지 않습니다 — `FkValueNotFound` 는 `AggregateException(FkValidationFailed, ...)` 의 `InnerExceptions` 로 모여 한 번에 통보됩니다.

자세한 흐름과 예제는 [3.6 외래 키](../03-usage/06-foreign-keys.md) 를 참고하세요.

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    int Id,
    string Name,
    [ForeignKey("CategoryTable", "Id")] int CategoryId);
```

---

<a id="attr-comparison"></a>
</br></br></br>

## `[GreaterThan(otherColumnName)]` / `[GreaterThanOrEqual]` / `[LessThan]` / `[LessThanOrEqual]`

같은 행의 다른 컬럼과 값의 크기를 비교합니다. 네 Attribute 는 비교 방향만 다릅니다.

|항목|내용|
|-|-|
|대상|레코드 파라미터. 중첩된 레코드의 파라미터 포함|
|인자|`otherColumnName` — 같은 레코드의 다른 파라미터 이름. `nameof(...)` 로 적습니다.|
|다중 허용|X (종류가 다른 것은 함께 붙일 수 있습니다. 예: `[GreaterThan(nameof(Min))] [LessThan(nameof(Max))]`)|
|대상 타입|정수와 실수 타입, `decimal`, `char`, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan`, `enum` 과 그 nullable. 두 파라미터의 타입이 같아야 합니다 (한쪽만 nullable 인 것은 허용). `string`, `bool`, 레코드에는 붙일 수 없습니다|
|검증 시점|스캐너와 빌드 (선언), 추출과 로드 (값)|
|대상 타입이 아닌 파라미터에 붙임|스캐너는 `ComparisonNotApplicable`, 빌드는 `SDP0016`|
|가리킨 이름이 같은 레코드에 없음|스캐너는 `ComparisonColumnNotFound`, 빌드는 `SDP0023`|
|두 파라미터의 타입이 다름|스캐너는 `ComparisonColumnTypeMismatch`, 빌드는 `SDP0024`|
|가리킨 파라미터가 컬렉션이거나 `[Ignore]`|빌드는 `SDP0025`. 스캐너는 컬렉션이면 `ComparisonColumnNotComparable`, `[Ignore]` 이면 스키마에 없는 파라미터라 `ComparisonColumnNotFound`|
|자기 자신을 가리킴|스캐너는 `ComparisonColumnIsSelf`, 빌드는 `SDP0026`|
|두 파라미터가 서로를 가리키며 같은 비교를 적음|경고. 스캐너는 `ComparisonDeclaredOnBothColumns`, 빌드는 `SDP0027`|

- 비교하는 두 컬럼 중 **한쪽에만** 붙입니다. `[GreaterThanOrEqual(nameof(Start))] End` 가 있으면 `Start` 에 `[LessThanOrEqual(nameof(End))]` 를 또 붙일 필요가 없습니다. 둘 다 붙이면 같은 검사를 두 번 적은 것이라 경고가 나옵니다.
- 규칙의 주인이 되는 컬럼에 붙입니다. 오류가 그 컬럼을 주어로 나옵니다. 종료일이 시작일 이후여야 하면 종료일에 `[GreaterThanOrEqual]` 을, 시작 체력이 최대 체력 이하여야 하면 시작 체력에 `[LessThanOrEqual]` 을 붙입니다.
- 한 컬럼이 아래와 위를 함께 가지면 그 컬럼에 Greater 쪽과 Less 쪽을 하나씩 붙입니다. 예: `[GreaterThanOrEqual(nameof(Min))] [LessThanOrEqual(nameof(Max))] int Value`
- 둘 중 하나라도 값이 null 이면 그 행은 검사하지 않습니다.
- `enum` 은 underlying 정수로 견줍니다. 순서는 셀에 적힌 이름이 아니라 enum 선언을 따르므로, 멤버가 작은 것부터 큰 것 순으로 선언된 enum 에만 붙입니다. 셀에 이름을 적었으면 오류에 `Common=0` 처럼 이름과 정수가 함께 나옵니다. 두 컬럼은 같은 enum 이어야 합니다.
- 중첩 레코드 안에 붙이면 그 레코드 안의 파라미터만 가리킬 수 있습니다. 레코드 원소 컬렉션이면 원소마다 검사합니다.
- 추출 오류에는 두 셀의 주소가, 로드 오류에는 CSV 파일과 행 번호가 함께 나옵니다.
- 세 컬럼 이상이 얽힌 조건이나 다른 컬럼 값에 따라 달라지는 비교는 테이블의 `Validate` 에 씁니다.

```csharp
[StaticDataRecord("Events", "Schedules")]
public sealed partial record ScheduleRecord(
    [Key] int Id,

    [DateTimeFormat("yyyy-MM-dd HH:mm")]
    DateTime StartAt,

    [DateTimeFormat("yyyy-MM-dd HH:mm")]
    [GreaterThan(nameof(StartAt))]
    DateTime EndAt);
```

---

<a id="attr-ignore"></a>
</br></br></br>

## `[Ignore]`

|항목|내용|
|-|-|
|대상|레코드 **또는** 레코드 파라미터|
|인자|없음|
|다중 허용|X|
|검증 시점|스캐너 (파라미터를 스키마에서 제외), 로드 (값을 읽지 않고 `default`)|

**레코드에 붙인 경우** — 스캐너 카탈로그에서만 제외됩니다. 추출기는 그 레코드를 추출 대상으로 보지 않습니다. 소스 제너레이터는 `[Ignore]` 를 보지 않으므로 `[StaticDataRecord]` 가 있으면 매퍼를 그대로 생성합니다.

**파라미터에 붙인 경우** — 그 파라미터는 Excel 컬럼이 아닌 것으로 취급됩니다. 스캐너가 스키마에서 제외하므로 타입 지원 검사도 하지 않습니다.

- 표준 헤더 생성기 출력에서 빠집니다.
- 추출기는 시트에 그 컬럼이 없어도 통과하고, 있어도 값을 검사하지 않고 CSV 에 싣지 않습니다.
- 로드 매퍼는 그 컬럼을 읽지 않고 파라미터에 `default` (`0`, `null` 등) 를 넣습니다. CSV 에 컬럼이 있든 없든 값은 무시됩니다.
- 읽는 값이 없으므로 `[ForeignKey]` / `[SwitchForeignKey]` 를 함께 붙이면 빌드 시 `SDP0230` 입니다.
- 파라미터가 모두 `[Ignore]` 인 레코드는 읽을 컬럼이 없으므로 다른 레코드의 파라미터 타입, 컬렉션의 원소, `FrozenDictionary` 의 value 로 쓸 수 없습니다. 스캐너는 `RecordParameterTypeHasNoParameters`, 빌드는 `SDP0033` 입니다.

```csharp
[Ignore]
[StaticDataRecord("GameItems", "Items")]
public sealed partial record DraftItemRecord(int Id, string Name);

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    int Id,
    string Name,
    [Ignore] int InternalCacheKey);   // 시트에 컬럼이 없어도 되고, 로드 시 0 이 들어감
```

---

<a id="attr-interval"></a>
</br></br></br>

## `[Interval(startColumnName, endColumnName)]`

테이블의 행들이 구간의 열을 이룰 때, 구간이 서로 겹치거나 사이가 비는 것을 검사합니다. 기간이 있는 이벤트, 점수나 경험치 구간 테이블에 씁니다.

|항목|내용|
|-|-|
|대상|`[StaticDataRecord]` 가 붙은 레코드|
|인자|`startColumnName`, `endColumnName` — 구간의 시작과 끝 파라미터 이름. `nameof(...)` 로 적습니다.|
|선택 인자|`GroupBy` — 이 파라미터의 값이 같은 행끼리만 견줍니다. `EndInclusive` (기본 `false`) — 끝 값이 구간에 들어가는지. `AllowGap` (기본 `true`) — 구간 사이가 비어도 되는지.|
|다중 허용|X|
|대상 타입|시작과 끝은 타입이 같은 정수, 실수, `decimal`, `char`, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan`, `enum`. 시작은 non-nullable, 끝은 nullable 일 수 있습니다. `GroupBy` 는 nullable 이 아닌 단일 값 파라미터입니다. 강타입 래퍼도 됩니다.|
|검증 시점|스캐너와 빌드 (선언), 추출 (시트의 모든 행), 로드 (CSV 의 모든 행, 테이블을 만들기 전)|
|가리킨 이름이 레코드에 없거나 `[Ignore]`|스캐너는 `IntervalColumnNotFound`, 빌드는 `SDP0028`|
|시작과 끝의 타입이 다르거나 대상 타입이 아님, 시작이 nullable|스캐너는 `IntervalColumnTypeNotSupported`, 빌드는 `SDP0029`|
|`GroupBy` 가 nullable, 컬렉션, 값이 여럿인 레코드|스캐너는 `IntervalGroupByNotSupported`, 빌드는 `SDP0030`|
|정수가 아닌 타입에 `EndInclusive = true`, `AllowGap = false`|스캐너는 `IntervalInclusiveGapRequiresInteger`, 빌드는 `SDP0031`|
|시작과 끝이 같은 파라미터|스캐너는 `IntervalColumnsMustDiffer`, 빌드는 `SDP0032`|

검사 규칙은 다음과 같습니다. 행을 시작 값 순서로 놓고 이웃한 두 행을 견줍니다.

|옵션|겹침|빈틈 (`AllowGap = false` 일 때만)|
|-|-|-|
|`EndInclusive = false`|다음 시작 < 앞의 끝|다음 시작 > 앞의 끝|
|`EndInclusive = true`|다음 시작 <= 앞의 끝|다음 시작 != 앞의 끝 + 1|

- 각 행에서 시작이 끝보다 뒤이면 실패합니다. 시작과 끝이 같은 것은 허용합니다.
- 끝이 null 인 행은 끝없이 이어지는 구간입니다. 같은 그룹에서 그 행보다 뒤에 시작하는 행이 있으면 겹친 것으로 봅니다.
- 시트의 행 순서는 상관없습니다.
- 추출과 로드 모두 시트의 모든 행을 함께 검사합니다. 테이블이 생성자에서 걸러 내는 행도 들어갑니다. 한 시트를 여러 테이블이 나눠 쓰고 나눈 묶음끼리만 견줘야 하면 나누는 기준 컬럼을 `GroupBy` 로 적습니다.
- 같은 CSV 를 읽는 테이블이 여럿이어도 로드의 오류는 한 번만 보고합니다.
- `enum` 은 [비교 Attribute](#attr-comparison) 와 같이 underlying 정수로 견주고, 오류에 `Rare=2` 처럼 이름과 정수를 함께 적습니다.
- `[StaticDataRecord]` 가 없는 레코드 (중첩 레코드 등) 에 붙인 `[Interval]` 은 검사하지 않습니다.
- 일부 행만 보는 조건, 다른 테이블에 있는 기간, 첫 구간의 시작이나 마지막 구간의 끝이 특정 값이어야 한다는 조건은 테이블의 `Validate` 에 씁니다. 끝 컬럼 없이 번호가 이어지는지만 보는 검사도 마찬가지입니다.

```csharp
[StaticDataRecord("Events", "Schedules")]
[Interval(nameof(StartAt), nameof(EndAt), GroupBy = nameof(EventGroup))]
public sealed partial record EventRecord(
    [Key] int Id,
    int EventGroup,
    [DateTimeFormat("yyyy-MM-dd HH:mm")] DateTime StartAt,
    [DateTimeFormat("yyyy-MM-dd HH:mm")] [NullString("")] DateTime? EndAt);

[StaticDataRecord("Growth", "Exp")]
[Interval(nameof(StartExp), nameof(MaxExp), EndInclusive = true, AllowGap = false)]
public sealed partial record ExpRecord(
    [Key] int Level,
    long StartExp,
    long MaxExp);
```

---

<a id="attr-key"></a>
</br></br></br>

## `[Key]`

|항목|내용|
|-|-|
|대상|레코드 파라미터|
|인자|없음|
|다중 허용|X (레코드당 하나)|
|검증 시점|스캐너 (Dictionary Value 레코드에서의 필수성), 빌드 (`SDP0003`, `SDP0017`, `SDP0022`), 추출 (중복 검사), 로드 (중복 검사)|

`[Key]` 가 의미를 갖는 자리는 네 곳입니다.

- **Dictionary (`FrozenDictionary`) 의 Value 레코드** — Dictionary 의 키를 어디서 뽑을지 알리기 위해 필수. 없으면 스캐너가 `KeyAttributeRequiredInDictionaryValue` 진단으로 거부. 자세한 예는 [5.1 Dictionary (FrozenDictionary)](./01-schemata.md#dictionary-frozendictionary) 참고.
- **ExcelColumnExtractor 의 중복 검사** — `[Key]` 가 붙은 컬럼의 값 중복을 추출 단계에서 검사합니다. 없으면 검사 자체를 스킵.
- **로드의 중복 검사** — 테이블을 만들기 전에 CSV 전체 행에서 키 값의 중복을 검사합니다. 추출과 달리 읽은 값으로 비교합니다.
- **테이블의 키 인덱스** — 테이블에 키로 찾는 `Get`, `TryGet` 이 생성됩니다. 아래 [`[NoKeyIndex]`](#attr-nokeyindex) 로 끕니다.

부수 규칙:

- 레코드 전체로 `[Key]` 는 최대 하나입니다 (스캐너가 `StaticDataRecordMustHaveAtMostOneKey` 예외를 발생. 빌드 시 `SDP0003`).
- `[Key]` 가 붙은 파라미터는 non-nullable 이어야 합니다 (스캐너가 `KeyAttributeMustBeNonNullable` 예외를 발생. 빌드 시 `SDP0022`).
- `[Key]` 는 컬렉션에 붙일 수 없습니다 (스캐너가 `KeyAttributeNotForCollection` 예외를 발생). 파라미터가 여럿인 레코드를 키로 쓰면 추출기의 중복 검사는 평탄화된 컬럼 전부를 묶어 비교합니다.
- enum 파라미터에 `[Key]` 를 붙이면 매핑 시 정의된 멤버인지 검사하지 않습니다 — [5.3 강타입 래퍼와 enum 키](./03-type-branding.md) 참고.

---

<a id="attr-length"></a>
</br></br></br>

## `[Length(length)]`

|항목|내용|
|-|-|
|대상|컬렉션 파라미터 (`ImmutableArray<T>`, `FrozenSet<T>`, `FrozenDictionary<K,V>`)|
|인자|`length` — 고정 길이|
|다중 허용|X|
|검증 시점|스캐너, 빌드|
|누락 시|허용. 시트/CSV 에서 `이름[0]`, `이름[1]`, … 가 이어지는 만큼이 길이가 된다 (표준 헤더 생성기는 `이름[0]` 만 제시). 번호가 0 부터 이어지지 않으면(`[1]` 부터 시작, 중간 번호 누락) 추출이 실패한다. 초과 인덱스 거부는 `[Length]` 가 있을 때만|
|배타 관계|`[SingleColumnCollection]` 과 함께 붙이면 스캐너가 `LengthAndSingleColumnCollectionMutuallyExclusive`, 빌드가 `SDP0013`. `[CountRange]` 와 함께 붙이면 스캐너가 `CountRangeAndLengthMutuallyExclusive`, 빌드가 `SDP0005`|
|오사용|컬렉션이 아닌 파라미터에 붙이면 스캐너가 `LengthAttributeNotApplicable`, 빌드 시 `SDP0016`. `length` 가 1 미만이면 스캐너가 `LengthMustBePositive`, 빌드 시 `SDP0014`|

Excel 헤더가 `Col[0]`, `Col[1]`, ..., `Col[length-1]` 로 펼쳐지는 다중 컬럼 방식입니다. 선언한 길이를 넘는 인덱스 헤더가 CSV 에 있으면 로드가 실패합니다.

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    int Id,
    string Name,
    [Length(3)] ImmutableArray<string> Tags);
```

자세한 예는 [5.1 컬렉션](./01-schemata.md#컬렉션) 을 참고하세요.

---

<a id="attr-nokeyindex"></a>
</br></br></br>

## `[NoKeyIndex]`

|항목|내용|
|-|-|
|대상|`StaticDataTable<TRecord>` 를 상속한 테이블 클래스|
|인자|없음|
|다중 허용|X|
|검증 시점|빌드 (소스 제너레이터가 키 인덱스와 `Get`, `TryGet` 을 만들지 않는다)|

레코드에 `[Key]` 가 있으면 테이블에 키 인덱스가 생성됩니다. 키로 찾지 않는 테이블은 이 Attribute 로 생성을 끕니다. 로드의 키 중복 검사에는 영향이 없습니다. 자세한 내용은 [3.4 StaticDataTable 구현](../03-usage/04-static-data-table.md) 을 참고하세요.

---

<a id="attr-nullstring"></a>
</br></br></br>

## `[NullString(nullString)]`

|항목|내용|
|-|-|
|대상|Nullable 파라미터 (또는 Nullable 원소를 가진 컬렉션)|
|인자|`nullString` — null 을 뜻하는 문자열 표현|
|다중 허용|X|
|검증 시점|스캐너 (존재 여부), 로드 (치환)|
|누락 시|스캐너가 `NullStringAttributeRequiredForNullable` (또는 ...Array, ...Set, ...Map) 예외를 발생. 빌드 시 `SDP0004`|
|인자가 `null`|스캐너 `AttributeArgumentMustNotBeNull`, 빌드 `SDP0020`|
|오사용|Non-nullable 에 붙이면 스캐너가 `NullStringAttributeNotAllowed` 예외를 발생. 빌드 시 `SDP0016` (Non-nullable, nullable 강타입 래퍼가 아닌 레코드, `FrozenDictionary` 파라미터 모두)|

CSV 셀 값이 이 문자열과 일치하면 `null` 로 해석합니다. 흔히 `"NULL"`, `""`, `"N/A"` 등을 씁니다.

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    int Id,
    string Name,
    [NullString("NULL")] string? Description);
```

`Description` 셀이 `NULL` 이면 `null`, 다른 문자열이면 그대로 매핑됩니다.

---

<a id="attr-range"></a>
</br></br></br>

## `[Range(min, max)]`

|항목|내용|
|-|-|
|대상|숫자형, `char`, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan`, `string`, `enum` 파라미터 (각 nullable 변형 포함). 이 타입을 원소로 하는 `ImmutableArray<T>`, `FrozenSet<T>` 에도 붙일 수 있고, 그때는 원소마다 검사한다|
|인자|`(int, int)`, `(double, double)`, `(Type, string, string)` 세 가지 오버로드. `Type` 인자는 사용되지 않고 (경계 문자열은 파라미터 타입으로 해석), 오버로드 구분용으로만 쓰임|
|다중 허용|X|
|검증 시점|빌드 (오버로드·경계 정합성), 추출 (`SchemaInfoScanner` 의 `RangeAttributeChecker`), 로드 (레코드 partial 에 생성되는 검증 헬퍼)|
|적용 불가 타입에 붙임|스캐너가 `RangeAttributeNotApplicable` 예외를 발생 (예: `bool` / `bool?` / 원소가 `bool` 인 컬렉션 / 레코드). 숫자 형태 `[Range(min, max)]` 를 숫자형이 아닌 타입 (`string`, `char`, `DateTime`, enum 과 그 컬렉션 등) 에 붙이면 스캐너 `RangeNumericFormOnlyForNumeric`, 빌드 `SDP0016`. 빌드는 숫자 형태를 레코드에 붙여도 `SDP0016`, `typeof` 형태를 지원하지 않는 타입에 붙이면 `SDP0004`|
|오버로드 오사용|`byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `float`, `double` 에 `typeof` 형태를 쓰면 빌드 시 `SDP0011` (숫자 형태 `[Range(1, 10)]` 로 작성하라는 안내). `long`, `ulong`, `decimal` 은 두 형태 모두 허용|
|경계 오류|경계가 타입 범위를 벗어나면 빌드 시 `SDP0010`, 최솟값이 최댓값보다 크면 `SDP0015`|
|누락 시|범위 검사 없이 진행|

값이 범위를 벗어나면 `ExcelColumnExtractor` 의 셀 호환성 검사와 런타임 로드 양쪽에서 실패합니다. 추출은 셀 주소가 든 오류를 로그에 남기고, 로드는 `AggregateException` 안에 CSV 파일과 행 번호를 적은 `InvalidOperationException` 이 들어 있고, 그 `InnerException` 이 `ArgumentOutOfRangeException` 입니다. 두 단계는 같은 경계 해석 규칙 — `string` 은 사전순 (`CompareOrdinal`), `char` 는 문자 코드 순, `DateTime` 계열 (`DateTime`·`DateTimeOffset`·`DateOnly`·`TimeOnly`) 은 `[DateTimeFormat]` 의 형식, `TimeSpan` 은 `[TimeSpanFormat]` 의 형식, `enum` 은 underlying 정수 — 을 사용하므로 검사 결과가 일치합니다.

숫자형은 두 인자 오버로드를 그대로 씁니다. `int` 등에 `[Range(typeof(int), "1", "10")]` 처럼 `typeof` 형태를 쓰면 빌드 시 `SDP0011` 로 거부됩니다.

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    int Id,
    string Name,
    [Range(0, 1_000_000)] int Price);
```

`long`, `ulong`, `decimal` 은 `int` / `double` 리터럴로 경계를 정확히 적을 수 없는 경우가 있어 `(Type, string, string)` 형태도 허용합니다.

```csharp
[Range(0, 1_000_000)] long Gold,                                  // 허용
[Range(typeof(long), "0", "9223372036854775807")] long Exp,       // 허용
[Range(typeof(decimal), "0.01", "99.99")] decimal Rate,           // 허용
```

비-숫자 타입은 `(Type, string, string)` 오버로드로 경계를 명시합니다. 경계 문자열은 파라미터 타입의 파싱 규칙에 맞춰 해석되며, 첫 번째 `Type` 인자는 참조되지 않습니다 (`DateTime` 파라미터에 `typeof(int)` 를 넘겨도 진단 없이 `DateTime` 으로 해석).

```csharp
// DateTime — [DateTimeFormat] 의 형식으로 경계를 적습니다
[DateTimeFormat("yyyy-MM-dd")]
[Range(typeof(DateTime), "2024-01-01", "2024-12-31")]
DateTime EventDate,

// TimeSpan — [TimeSpanFormat] 의 형식으로 경계를 적습니다
[TimeSpanFormat("c")]
[Range(typeof(TimeSpan), "00:00:00", "01:00:00")]
TimeSpan Duration,

// DateOnly / TimeOnly — 마찬가지로 [DateTimeFormat] 의 형식으로 경계를 적습니다
[DateTimeFormat("yyyy-MM-dd")]
[Range(typeof(DateOnly), "2026-03-01", "2027-02-28")]
DateOnly Start,

[DateTimeFormat("HH:mm")]
[Range(typeof(TimeOnly), "08:00", "17:00")]
TimeOnly StartTime,

// string — 사전순 비교 (CompareOrdinal, 문화권 무관)
[Range(typeof(string), "apple", "zebra")]
string Tag,

// char — 문자 하나로 경계를 적습니다. 문자 코드 순으로 비교됩니다
[Range(typeof(char), "A", "E")]
char Rank,

// enum — 멤버 이름으로 경계 지정. underlying 정수로 비교됩니다
[Range(typeof(Tier), "Low", "High")]
Tier Grade,

// Key enum — underlying 정수 문자열로 경계 지정
[Key]
[Range(typeof(ItemId), "100", "1000")]
ItemId Id,
```

Nullable 변형 (`int?`, `DateTime?`, `string?`, `Tier?` 등) 도 그대로 지원합니다. 셀 값이 `[NullString]` 으로 매칭되면 Range 검사는 생략되고, non-null 값에는 inner 타입의 Range 검사가 그대로 적용됩니다.

---

<a id="attr-regularexpression"></a>
</br></br></br>

## `[RegularExpression(pattern)]`

|항목|내용|
|-|-|
|대상|`string` 또는 `string?` 파라미터. 원소가 `string` / `string?` 인 `ImmutableArray<T>`, `FrozenSet<T>` 에 붙이면 원소마다 검사|
|인자|`pattern` — [.NET 정규식 패턴](https://learn.microsoft.com/dotnet/standard/base-types/regular-expression-language-quick-reference)|
|다중 허용|X|
|검증 시점|스캐너 (타입 확인), 추출 / 로드 (`Regex.IsMatch`)|
|누락 시|정규식 검사 없이 진행|
|오사용|`string` / `string?` 이나 그 컬렉션이 아닌 타입에 붙이면 스캐너가 `RegularExpressionAttributeOnlyForString` 예외를 발생. 빌드 시 `SDP0016`|

패턴과 일치하지 않는 값이 있으면 `ExcelColumnExtractor` 의 셀 호환성 검사와 런타임 로드 양쪽에서 실패합니다. `string?` 에 붙은 경우, 셀 값이 `[NullString]` 으로 매칭되면 `null` 로 해석되어 패턴 검사를 건너뜁니다.

컬렉션에 붙이면 원소 하나하나가 패턴과 일치해야 합니다. 단일 컬럼 모드에서는 구분자로 나눈 조각마다 검사하므로, `[RegularExpression(".+")]` 를 붙이면 비어 있는 원소(`a,,b`)를 막을 수 있습니다.

```csharp
[SingleColumnCollection(",")][RegularExpression(".+")] ImmutableArray<string> Tags
```

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    int Id,
    string Name,
    [RegularExpression(@"^icons/[a-z]+\.png$")] string IconPath);
```

---

<a id="attr-singlecolumncollection"></a>
</br></br></br>

## `[SingleColumnCollection(separator = ",")]`

|항목|내용|
|-|-|
|대상|`ImmutableArray<T>` 또는 `FrozenSet<T>` (Dictionary 에는 불가)|
|인자|`separator` (기본값 `","`)|
|다중 허용|X|
|검증 시점|스캐너 / 빌드 / 로드|
|누락 시|다중 컬럼 방식 (`이름[i]` 헤더) 으로 해석|
|배타 관계|`[Length]` 와 함께 붙이면 스캐너가 `LengthAndSingleColumnCollectionMutuallyExclusive`, 빌드가 `SDP0013` 으로 거부. 원소 수를 제한하려면 `[CountRange]` 를 쓴다|
|빈 `separator`|스캐너는 막지 않고 빌드 시 `SDP0004`|
|`separator` 가 `null`|스캐너 `AttributeArgumentMustNotBeNull`, 빌드 `SDP0020`|
|비고|원소가 레코드면 스캐너가 `SingleColumnArrayOnlyPrimitive` (Array), `SingleColumnHashSetOnlyPrimitive` (Set) 예외를 발생 (빌드 시 `SDP0004`). Dictionary (FrozenDictionary) 에 붙이면 스캐너 `SingleColumnCollectionNotForMap`, 빌드 `SDP0009`. 컬렉션이 아닌 파라미터에 붙이면 스캐너 `SingleColumnCollectionNotForUnsupportedCollection`, 빌드 `SDP0016`|

하나의 셀에 `"a,b,c"` 형태로 여러 값을 몰아 넣는 방식입니다. 분할된 원소 개수에 제약이 필요하면 [`[CountRange]`](#attr-countrange) 를 함께 붙입니다 (선택).

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    int Id,
    string Name,
    [SingleColumnCollection(",")] ImmutableArray<string> Tags);
```

---

<a id="attr-staticdatarecord"></a>
</br></br></br>

## `[StaticDataRecord(excelFileName, sheetName, startCell?)]`

|항목|내용|
|-|-|
|대상|레코드|
|인자|`excelFileName` (확장자 제외), `sheetName`, `startCell` (선택, 기본 `null`)|
|다중 허용|X|
|검증 시점|스캐너 / 추출 / 로드 각 단계에서 요구됨|
|누락 시|`ExcelColumnExtractor` 는 추출 대상 레코드가 하나도 없을 때 그 경로에 `[StaticDataRecord]` 를 붙인 레코드가 없다는 오류로 종료. `StaticDataTable<TRecord>` 의 레코드에 없으면 빌드 시 `SDP0215`.|
|`startCell` 이 빈 문자열 / 공백|`ExcelColumnExtractor` 가 `EmptyStartCellInAttribute` 예외를 발생|
|이 Attribute 를 붙인 레코드에 주 생성자가 없음|빌드 시 `SDP0006`|
|이 Attribute 를 붙인 레코드가 `partial` 이 아님|빌드 시 `SDP0001` (감싸는 타입이 `partial` 이 아니면 `SDP0002`)|
|이 Attribute 를 붙인 레코드가 제네릭|빌드 시 `SDP0012`|

이 Attribute 가 없는 레코드는 "정적 데이터 테이블 대상이 아닌 보조 레코드" 로 간주되어 추출/로드 대상에서 제외됩니다.

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(int Id, string Name);
```

세 번째 인자 `startCell` 은 이 레코드가 대응하는 시트의 헤더 시작 셀을 레코드 단위로 지정합니다. 지정하면 `ExcelColumnExtractor` 의 `--start-cell` 옵션보다 우선합니다. 한 프로젝트 안에서 대부분의 시트가 같은 시작 셀을 쓰되 일부만 다른 자리에서 시작할 때 유용합니다.

```csharp
// 다른 시트와 달리 이 시트만 B3 에서 헤더가 시작
[StaticDataRecord("GameItems", "Quests", "B3")]
public sealed partial record QuestRecord(int Id, string Title);
```

---

<a id="attr-switchforeignkey"></a>
</br></br></br>

## `[SwitchForeignKey(conditionColumnName, conditionValue, tableSetName, recordColumnName)]`

|항목|내용|
|-|-|
|대상|레코드 파라미터. 테이블 레코드 안에 중첩된 레코드의 파라미터 포함 (조건 컬럼은 그 중첩 레코드 안에서 찾는다)|
|인자|`conditionColumnName`, `conditionValue`, `tableSetName`, `recordColumnName`|
|다중 허용|O (`AllowMultiple = true`)|
|검증 시점|스캐너 (`[ForeignKey]`·`[SwitchForeignKey]` 를 함께 붙이는 것을 차단, 중복 조건 차단) + 빌드 (조건 컬럼·타겟 존재, 조건값 형식, 중복 조건) + 로드 (조건 매칭, 참조 값 검증)|
|`[ForeignKey]` 와 함께 붙임|스캐너는 `FkSwitchFkConflict`, 빌드는 `SDP0204` 로 거부|
|같은 `(conditionColumnName, conditionValue)` 가 두 번 이상 붙음|스캐너는 `SwitchForeignKeyDuplicateCondition`, 빌드는 `SDP0208` 로 거부. 형식만 다른 같은 값 (예: `1` 과 `01`) 은 `SDP0225`|
|한 파라미터의 `[SwitchForeignKey]` 들이 서로 다른 `conditionColumnName` 을 사용|빌드 시 `SDP0210`|
|타겟이 TableSet 에 없음|빌드 시 `SDP0205`|
|타겟이 `[SingleColumnCollection]` 컬럼|빌드 시 `SDP0207`|
|타겟이 컬렉션 타입 컬럼|빌드 시 `SDP0214`|
|`conditionColumnName` 이 같은 레코드 안에 없음|빌드 시 `SDP0209`. 중첩 레코드 안에 붙였다면 바깥 레코드의 컬럼은 조건이 될 수 없다|
|강타입 래퍼의 안쪽 파라미터에 붙임|빌드 시 `SDP0229`. 강타입 래퍼로 선언한 파라미터 앞에 붙인다|
|`[Ignore]` 파라미터에 붙임|빌드 시 `SDP0230`. 읽지 않는 컬럼은 검사할 값이 없다|
|조건 컬럼이 컬렉션 타입|빌드 시 `SDP0224`|
|조건 컬럼이 단일 값 타입이 아님 (강타입 래퍼)|빌드 시 `SDP0227`|
|실수·날짜·시간 조건값이 조건 컬럼 타입으로 해석되지 않음 (날짜·시간은 조건 컬럼의 형식 기준). string 조건 컬럼은 어떤 값이든 받는다|빌드 시 `SDP0228`|
|타겟 컬럼명이 없음|빌드 시 `SDP0206`|
|참조 컬럼과 타겟 컬럼의 타입이 다름. 참조 컬럼이 non-nullable 인데 타겟 컬럼이 nullable 인 경우도 포함|빌드 시 `SDP0211`|
|`conditionValue` 가 조건 컬럼 타입으로 해석되지 않음|빌드 시 enum 은 `SDP0212`, 정수·bool·char·Guid 는 `SDP0220` ~ `SDP0223`, 실수·날짜·시간은 `SDP0228`|
|조건 컬럼 값이 어느 분기에도 매칭되지 않음|값 검증 단계에서 `SwitchFkConditionValueNotMatched` 예외를 발생|
|값 검증 실패|`AggregateException(FkValidationFailed, ...)` 내부에 `SwitchFkValueNotFound` (조건값 포함) 예외를 발생|

같은 파라미터 값이 **다른 컬럼의 값에 따라 다른 테이블을 참조** 해야 할 때 씁니다. 자세한 흐름과 예제는 [3.6 외래 키](../03-usage/06-foreign-keys.md) 를 참고하세요.

로드 단계 예외도 단독으로 던져지지 않습니다 — `SwitchFkConditionValueNotMatched`, `FkValueNotFound` 모두 `AggregateException(FkValidationFailed, ...)` 의 `InnerExceptions` 로 모여 한 번에 통보됩니다.

```csharp
[StaticDataRecord("GameItems", "Rewards")]
public sealed partial record RewardRecord(
    int Id,
    string Kind, // "Item" | "Currency"

    [SwitchForeignKey(nameof(Kind), "Item",     "ItemTable",     "Id")]
    [SwitchForeignKey(nameof(Kind), "Currency", "CurrencyTable", "Id")]
    int TargetId);
```

---

<a id="attr-timespanformat"></a>
</br></br></br>

## `[TimeSpanFormat(format)]`

|항목|내용|
|-|-|
|대상|`TimeSpan` 또는 `TimeSpan?` 타입 파라미터 (컬렉션 원소 포함)|
|인자|`format` — .NET 표준 TimeSpan 형식 문자열 ([표준](https://learn.microsoft.com/dotnet/standard/base-types/standard-timespan-format-strings), [사용자 지정](https://learn.microsoft.com/dotnet/standard/base-types/custom-timespan-format-strings))|
|다중 허용|X|
|검증 시점|스캐너 (존재 여부), 추출 (`TimeSpan.TryParseExact`), 로드 (`TimeSpan.TryParseExact`)|
|누락 시|스캐너가 `TimeSpanFormatAttributeRequired` 예외를 발생. 빌드 시 `SDP0004`|
|오사용|비 `TimeSpan` 타입에 붙이면 스캐너가 `TimeSpanFormatAttributeNotApplicable` 예외를 발생. 빌드 시 `SDP0016`|

`TimeSpan` 도 이 Attribute 없이는 사용할 수 없습니다. 추출 시 셀 값 검증과 런타임 매핑 모두 동일한 `format` 으로 `TryParseExact` 를 호출하므로, format 과 어긋난 형식은 양쪽에서 실패합니다.

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    int Id,
    string Name,
    [TimeSpanFormat(@"hh\:mm\:ss")] TimeSpan Cooldown);
```

---

[← 이전: 5.1 지원 타입 (Schemata)](./01-schemata.md) | [목차](../README.md) | [다음: 5.3 강타입 래퍼와 enum 키 →](./03-type-branding.md)

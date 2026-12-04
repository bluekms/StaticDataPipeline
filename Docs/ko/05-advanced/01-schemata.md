# 5.1 지원 타입 (Schemata)

Sdp 는 레코드의 파라미터 타입을 정적 분석해, 그 타입이 CSV 셀 값으로 표현 가능한지 검사합니다. 이 장은 **어떤 타입이 허용되는지**, **각 타입에 어떤 Attribute 를 붙일 수 있는지**, **어떤 Attribute 가 필수인지** 를 정리합니다.

각 Attribute 의 자세한 설명은 [5.2 Attribute 카탈로그](./02-attributes.md) 로 미루고, 여기서는 Schemata 관점에서만 다룹니다. Attribute 이름을 클릭하면 해당 항목으로 이동합니다.

## 목차

문서 등장순입니다.

- [한눈에 보기](#한눈에-보기)
- 단일 값
  - [bool](#bool), [bool?](#bool-1)
  - [byte](#byte), [byte?](#byte-1)
  - [sbyte](#sbyte), [sbyte?](#sbyte-1)
  - [char](#char), [char?](#char-1)
  - [short](#short), [short?](#short-1)
  - [ushort](#ushort), [ushort?](#ushort-1)
  - [int](#int), [int?](#int-1)
  - [uint](#uint), [uint?](#uint-1)
  - [long](#long), [long?](#long-1)
  - [ulong](#ulong), [ulong?](#ulong-1)
  - [float](#float), [float?](#float-1)
  - [double](#double), [double?](#double-1)
  - [decimal](#decimal), [decimal?](#decimal-1)
  - [string](#string), [string?](#string-1)
  - [DateTime](#datetime), [DateTime?](#datetime-1)
  - [TimeSpan](#timespan), [TimeSpan?](#timespan-1)
  - [DateOnly](#dateonly), [DateOnly?](#dateonly-1)
  - [TimeOnly](#timeonly), [TimeOnly?](#timeonly-1)
  - [DateTimeOffset](#datetimeoffset), [DateTimeOffset?](#datetimeoffset-1)
  - [Guid](#guid), [Guid?](#guid-1)
  - [enum](#enum), [enum?](#enum-1)
- 컬렉션
  - [기본 Array / Set](#기본-array--set)
  - [단일 컬럼 컬렉션](#단일-컬럼-컬렉션)
  - [레코드 Array / Set](#레코드-array--set)
  - [Dictionary (FrozenDictionary)](#dictionary-frozendictionary)
  - [컬렉션 자체 제약](#컬렉션-자체에-대한-제약)
- [중첩 레코드](#중첩-레코드)

</br></br></br>

## 한눈에 보기

Sdp 가 받는 타입은 세 범주입니다.

```mermaid
flowchart TB
    Root["레코드 파라미터 타입"]
    Single["단일 값<br/>bool, int, double, string, DateTime, TimeSpan, enum, ..."]
    Collection["컬렉션<br/>ImmutableArray / FrozenSet / FrozenDictionary"]
    Nested["중첩 레코드"]

    Root --> Single
    Root --> Collection
    Root --> Nested

    Single -.-> Nullable["Nullable&lt;T&gt; 형태 지원"]
```

`DateOnly` 와 `TimeOnly` 는 .NET 6 이상 타깃에서만 쓸 수 있습니다. Sdp 의 netstandard2.1 빌드 (유니티 사전 생성 반입) 에는 이 두 타입이 없으므로, 유니티가 소비하는 레코드에는 `DateTime` 또는 `DateTimeOffset` 을 씁니다. `DateTimeOffset` 과 `Guid` 는 모든 타깃에서 됩니다.

각 항목은 다음 양식으로 정리합니다.

- **파싱**: CSV 셀 값을 읽어 들이는 방식
- **필수 Attribute**: 해당 타입에 반드시 붙어 있어야 하는 Attribute
- **사용 가능한 Attribute**: 해당 타입에 의미 있게 붙일 수 있는 Attribute (필수에 적힌 것은 다시 적지 않습니다)

`[ColumnName]`, `[Ignore]`, `[Key]`, `[ForeignKey]`, `[SwitchForeignKey]` 는 자리에 맞기만 하면 어떤 단일 값 타입에도 붙일 수 있으므로 각 항목의 "사용 가능한 Attribute" 에서는 따로 적지 않습니다. 단, `[Key]` 는 nullable 타입에 붙일 수 없습니다. `[GreaterThan]` 같은 두 컬럼 비교 Attribute 는 `bool`, `string`, `Guid` 를 뺀 단일 값 타입에 붙일 수 있습니다. 자세한 명세와 사용 예는 [5.2](./02-attributes.md) 를 참고하세요.

> **파싱 단계 보충** — 아래 항목의 "파싱" 표기는 추출 단계 (`ExcelColumnExtractor` 가 각 컬럼의 스키마로 셀 값을 검증) 기준입니다. 런타임은 소스 제너레이터가 레코드에 생성한 `MapFromCsvRow` 가 검증된 CSV 의 문자열을 다음과 같이 변환합니다. 변환은 `Sdp.dll` 의 `CsvMapperHelper` 가 `TryParse` 계열로 하고, 실패하면 컬럼 이름과 값을 적은 `FormatException` 을 던집니다.
> - `enum` — 생성된 `switch` 로 멤버 이름(또는 정수 문자열) 을 매칭 (대소문자 구별). 정의되지 않은 값은 실패하며, `[Key]` enum 은 정의되지 않은 정수 값도 캐스트로 받는다 (쉼표로 조합한 값은 받지 않는다).
> - `DateTime` / `DateTimeOffset` / `DateOnly` / `TimeOnly` — `TryParseExact` 를 `[DateTimeFormat]` 의 format 으로, `TimeSpan` — `TryParseExact` 를 `[TimeSpanFormat]` 의 format 으로 호출.
> - `Guid` — `Guid.TryParse`. `D`·`B`·`N` 등 .NET 이 받는 형식과 대소문자를 모두 받습니다.
> - `string` — 셀 값을 그대로 사용 (별도 변환 없음).
> - 정수 타입 (`byte` ~ `ulong`) — `TryParse(value, NumberStyles.Integer, InvariantCulture)`. 추출기도 같은 스타일로 검사하므로 셀 `1,000` 이나 `1.0` 은 추출 단계에서 거부됩니다. 정수 컬럼에는 자릿수 구분 기호와 소수점 없이 적어야 합니다.
> - `float` / `double` — `TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, InvariantCulture)`. 추출기와 같은 스타일.
> - `decimal` — `TryParse(value, NumberStyles.Number, InvariantCulture)`. 추출기와 같은 스타일.
> - `bool` / `char` — `bool.TryParse(value)`, `char.TryParse(value)`.
>
> 변환을 마친 값에 [`[Range]`](./02-attributes.md#attr-range), [`[RegularExpression]`](./02-attributes.md#attr-regularexpression), [`[CountRange]`](./02-attributes.md#attr-countrange) 가 붙어 있으면, 런타임도 추출 단계와 같은 규칙으로 값을 다시 한번 검사합니다.
>
> `[Key]` 가 붙은 컬럼의 값 중복도 런타임이 테이블을 만들기 전에 다시 검사합니다.
>
> 다만 레코드/Attribute 선언 정합성은 추출 단계(선언 검사 포함)에서만 검사합니다. 추출 단계를 거치지 않은 CSV 를 런타임에 직접 넣으면 이런 검사가 빠지므로, 정상적인 파이프라인은 항상 추출기를 거친 CSV 만 운영에 올립니다.

---

</br></br></br>

## 단일 값

### `bool`

- 파싱: `bool.TryParse` (대소문자 무시)
- 필수 Attribute: 없음
- 사용 가능한 Attribute: —

</br>

### `bool?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `bool.TryParse`
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: —

</br>

### `byte`

- 파싱: `byte.TryParse` (InvariantCulture)
- 필수 Attribute: 없음
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `byte?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `byte.TryParse`
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `sbyte`

- 파싱: `sbyte.TryParse` (InvariantCulture)
- 필수 Attribute: 없음
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `sbyte?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `sbyte.TryParse`
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `char`

- 파싱: 단일 문자
- 필수 Attribute: 없음
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `char?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 단일 문자
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `short`

- 파싱: `short.TryParse` (InvariantCulture)
- 필수 Attribute: 없음
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `short?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `short.TryParse`
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `ushort`

- 파싱: `ushort.TryParse` (InvariantCulture)
- 필수 Attribute: 없음
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `ushort?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `ushort.TryParse`
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `int`

- 파싱: `int.TryParse` (InvariantCulture)
- 필수 Attribute: 없음
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `int?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `int.TryParse`
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `uint`

- 파싱: `uint.TryParse` (InvariantCulture)
- 필수 Attribute: 없음
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `uint?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `uint.TryParse`
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `long`

- 파싱: `long.TryParse` (InvariantCulture)
- 필수 Attribute: 없음
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `long?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `long.TryParse`
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `ulong`

- 파싱: `ulong.TryParse` (InvariantCulture)
- 필수 Attribute: 없음
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `ulong?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `ulong.TryParse`
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `float`

- 파싱: `float.TryParse` (InvariantCulture)
- 필수 Attribute: 없음
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `float?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `float.TryParse`
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `double`

- 파싱: `double.TryParse` (InvariantCulture)
- 필수 Attribute: 없음
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `double?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `double.TryParse`
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `decimal`

- 파싱: `decimal.TryParse` (InvariantCulture)
- 필수 Attribute: 없음
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `decimal?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `decimal.TryParse`
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `string`

- 파싱: 셀 값을 그대로 문자열로 사용
- 필수 Attribute: 없음
- 사용 가능한 Attribute: [`[RegularExpression]`](./02-attributes.md#attr-regularexpression), [`[Range]`](./02-attributes.md#attr-range) (ordinal 비교 — `CompareOrdinal`, 문화권 무관)

</br>

### `string?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 그대로 문자열
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[RegularExpression]`](./02-attributes.md#attr-regularexpression), [`[Range]`](./02-attributes.md#attr-range) (ordinal 비교 — `CompareOrdinal`, 문화권 무관)

</br>

### `DateTime`

- 파싱: `DateTime.TryParseExact(cell, format, InvariantCulture)`
- 필수 Attribute: [`[DateTimeFormat]`](./02-attributes.md#attr-datetimeformat)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `DateTime?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `DateTime.TryParseExact`
- 필수 Attribute: [`[DateTimeFormat]`](./02-attributes.md#attr-datetimeformat), [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `TimeSpan`

- 파싱: `TimeSpan.TryParseExact(cell, format, InvariantCulture)`
- 필수 Attribute: [`[TimeSpanFormat]`](./02-attributes.md#attr-timespanformat)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `TimeSpan?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `TimeSpan.TryParseExact`
- 필수 Attribute: [`[TimeSpanFormat]`](./02-attributes.md#attr-timespanformat), [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `DateOnly`

- 파싱: `DateOnly.TryParseExact(cell, format, InvariantCulture)`
- 필수 Attribute: [`[DateTimeFormat]`](./02-attributes.md#attr-datetimeformat)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)
- .NET 6 이상 타깃 전용 (위 참고)

</br>

### `DateOnly?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `DateOnly.TryParseExact`
- 필수 Attribute: [`[DateTimeFormat]`](./02-attributes.md#attr-datetimeformat), [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `TimeOnly`

- 파싱: `TimeOnly.TryParseExact(cell, format, InvariantCulture)`
- 필수 Attribute: [`[DateTimeFormat]`](./02-attributes.md#attr-datetimeformat)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)
- .NET 6 이상 타깃 전용 (위 참고). Excel 에 시각만 입력한 셀 (`13:45`) 은 추출기가 컬럼의 `[DateTimeFormat]` 문자열로 변환합니다 ([3.1](../03-usage/01-record-to-excel.md)).

</br>

### `TimeOnly?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `TimeOnly.TryParseExact`
- 필수 Attribute: [`[DateTimeFormat]`](./02-attributes.md#attr-datetimeformat), [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `DateTimeOffset`

- 파싱: `DateTimeOffset.TryParseExact(cell, format, InvariantCulture)`
- 필수 Attribute: [`[DateTimeFormat]`](./02-attributes.md#attr-datetimeformat)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)
- 형식에 `zzz` 처럼 오프셋 지정자를 넣고 셀은 텍스트로 적습니다 (`2026-03-01 00:00:00 +09:00`). Excel 날짜 셀은 오프셋을 담지 못합니다.

</br>

### `DateTimeOffset?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `DateTimeOffset.TryParseExact`
- 필수 Attribute: [`[DateTimeFormat]`](./02-attributes.md#attr-datetimeformat), [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range)

</br>

### `Guid`

- 파싱: `Guid.TryParse(cell)`
- 필수 Attribute: 없음
- 사용 가능한 Attribute: 없음 ([`[Range]`](./02-attributes.md#attr-range) 와 [`[DateTimeFormat]`](./02-attributes.md#attr-datetimeformat) 은 붙일 수 없습니다)

</br>

### `Guid?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 `Guid.TryParse`
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)

</br>

### `enum`

- 파싱: 추출기는 enum 멤버 이름만 허용합니다 (정수 `1`, 대소문자가 다른 `weapon` 모두 추출 실패). 로드 시 생성된 매퍼는 멤버 이름과 멤버의 정수 값 문자열 (예: `1`) 을 모두 받습니다. 대소문자는 구분합니다. `[Key]` 가 아니면 정의된 값만 통과.
- 필수 Attribute: 없음
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range) (underlying integer 비교)
- 비고: [`[Key]`](./02-attributes.md#attr-key) 와 함께 쓰면 추출기와 로드 매퍼 모두 멤버 이름과 정수 문자열을 받고, 미정의 정수 값은 캐스트로 통과시킵니다. 멤버 이름이 아니면서 enum 의 기반 타입 정수로 해석되지 않는 문자열은 추출에서 실패합니다. 이 덕분에 ID 코드 공간으로 활용 가능 (→ [5.3 강타입 래퍼와 enum 키](./03-type-branding.md)).
- 선언 위치: enum 은 레코드 소스 폴더 안의 어느 `.cs` 파일에 선언해도 됩니다. `System.DayOfWeek` 처럼 BCL 에 있는 enum 은 선언 없이 그대로 쓸 수 있고, 멤버 이름 매칭 규칙은 직접 선언한 enum 과 같습니다. 유니티처럼 다른 런타임을 대상으로 한다면 그 런타임의 BCL 에도 있는 멤버만 데이터에 적습니다. 소비 프로젝트의 다른 어셈블리에 선언한 enum 은 추출기가 알 수 없으므로 레코드 소스 폴더로 옮깁니다.
- using: 추출기와 헤더 생성기는 프로젝트의 `ImplicitUsings` 를 모릅니다. BCL enum 은 `System.DayOfWeek` 처럼 전체 이름으로 적거나, 그 파일에 `using System;` 을 두거나, 레코드 소스 폴더에 `global using System;` 을 적은 파일을 둡니다. IDE 가 `System.` 이나 `using System;` 을 필요 없다고 표시해도 지우면 빌드는 되지만 추출이 실패합니다.

</br>

### `enum?`

- 파싱: 셀 값이 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 같으면 `null`, 아니면 enum 멤버 이름으로 매칭
- 필수 Attribute: [`[NullString]`](./02-attributes.md#attr-nullstring)
- 사용 가능한 Attribute: [`[Range]`](./02-attributes.md#attr-range) (underlying integer 비교)

---

</br></br></br>

## 컬렉션

세 가지 컬렉션 타입이 지원됩니다.

|컬렉션 형태|길이 고정 (선택)|
|-|-|
|`ImmutableArray<T>`|[`[Length(n)]`](./02-attributes.md#attr-length)|
|`FrozenSet<T>`|[`[Length(n)]`](./02-attributes.md#attr-length)|
|`FrozenDictionary<K, V>`|[`[Length(n)]`](./02-attributes.md#attr-length)|

`ImmutableArray<T>` 와 `FrozenSet<T>` 의 원소가 기본 타입 단일 값일 때만 추가로 **단일 컬럼 모드** ([`[SingleColumnCollection]`](./02-attributes.md#attr-singlecolumncollection)) 를 쓸 수 있습니다. 분할된 원소 개수에 제약이 필요하면 [`[CountRange]`](./02-attributes.md#attr-countrange) 를 함께 붙입니다 (선택).

원소가 nullable 인 Array / Set (`ImmutableArray<int?>`, `FrozenSet<DateTime?>`, `ImmutableArray<string?>` 등) 은 컬렉션 파라미터 자리에 [`[NullString]`](./02-attributes.md#attr-nullstring) 이 필수입니다. 어느 모드 (Length / SingleColumnCollection) 인지와 무관합니다.

Dictionary (`FrozenDictionary<K, V>`) 의 Value 는 레코드만 가능합니다. `FrozenDictionary<int, string>` 처럼 기본 타입 값을 두면 스캐너가 "타입은 지원하지 않습니다" 로, 빌드가 `SDP0004` 로 거부하고, `FrozenDictionary<int, string?>` 은 스캐너가 "Dictionary 의 값 타입은 nullable 일 수 없습니다" 로 거부합니다. Dictionary 파라미터에 `[NullString]` 을 붙이면 빌드 시 `SDP0016` 입니다.

### 기본 Array / Set

원소 타입 `T` 가 `bool`, `int`, `string`, `DateTime`, enum 등 단일 값인 경우입니다. **다중 컬럼 방식** — `[Length(n)]` 을 붙이면 길이가 고정되고, 생략하면 시트가 길이를 정합니다. 헤더가 `Col[0]`, `Col[1]`, ... `Col[n-1]` 로 펼쳐집니다.

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    int Id,
    string Name,
    [Length(3)] ImmutableArray<string> Tags);
```

표준 헤더 생성기가 출력하는 헤더 (탭 구분, 가독성을 위해 정렬):

```
Id    Name    Tags[0]    Tags[1]    Tags[2]
```

Excel 시트는 다음과 같이 채워집니다.

|       | **A** | **B**  | **C**     | **D**         | **E**     |
|-------|-------|--------|-----------|---------------|-----------|
| **1** | Id    | Name   | Tags[0]   | Tags[1]       | Tags[2]   |
| **2** | 1     | Potion | heal      | consumable    | small     |
| **3** | 2     | Sword  | melee     | iron          | starter   |

`[Length(n)]` 은 상한이기도 합니다. CSV 헤더에 `Tags[0]`, `Tags[1]`, `Tags[2]` 처럼 선언한 길이를 넘는 인덱스가 있으면 로드가 `'Tags[2]' 컬럼이 컬렉션 'Tags'에 선언한 길이(2)를 넘습니다.` 로 실패합니다.

`[Length]` 는 선택입니다. 없으면 길이는 시트가 정합니다. 표준 헤더 생성기는 첫 묶음(`Tags[0]`)만 제시하고 데이터 작업자가 `Tags[1]`, `Tags[2]`, … 를 필요한 만큼 덧붙이며, 추출기는 시트에서 인덱스가 0 부터 이어지는 만큼을 읽고(0 개도 가능), 로드 매퍼도 CSV 헤더의 인덱스를 그대로 따릅니다. 모든 행의 길이를 고정하고 초과 인덱스를 막고 싶을 때 `[Length(n)]` 을 붙입니다. 단일 컬럼 방식에서 정확히 n 개를 요구하려면 `[CountRange(n, n)]` 으로 적습니다.

원소가 `DateTime`·`DateTimeOffset`·`DateOnly`·`TimeOnly` / `TimeSpan` 이면 컬렉션 파라미터에 각각 [`[DateTimeFormat]`](./02-attributes.md#attr-datetimeformat) / [`[TimeSpanFormat]`](./02-attributes.md#attr-timespanformat) 이 필수입니다.

```csharp
[StaticDataRecord("Events", "Schedules")]
public sealed partial record ScheduleRecord(
    int Id,
    string Title,
    [DateTimeFormat("yyyy-MM-dd")]
    [Length(2)] ImmutableArray<DateTime> Period);
```

표준 헤더:

```
Id    Title    Period[0]    Period[1]
```

### 단일 컬럼 컬렉션

`ImmutableArray<T>` / `FrozenSet<T>` 의 원소가 기본 타입 단일 값일 때, 한 셀에 구분자로 묶어 두는 모드입니다. `[SingleColumnCollection(",")]` 로 표시합니다. 분할된 원소 개수에 제약이 필요하면 [`[CountRange(min, max)]`](./02-attributes.md#attr-countrange) 를 함께 붙입니다 (선택).

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    int Id,
    string Name,
    [SingleColumnCollection(",")][CountRange(1, 5)] ImmutableArray<string> Tags);
```

표준 헤더:

```
Id    Name    Tags
```

Excel 시트:

|       | **A** | **B**  | **C**                  |
|-------|-------|--------|------------------------|
| **1** | Id    | Name   | Tags                   |
| **2** | 1     | Potion | heal,consumable,small  |
| **3** | 2     | Sword  | melee,iron             |

셀 값을 분할하는 규칙은 추출 단계와 로드 단계가 같습니다.

- 구분자로 나눈 각 조각의 앞뒤 공백을 제거합니다. `Weapon, Armor` 는 `Weapon`, `Armor` 두 개입니다.
- 비어 있거나 공백뿐인 조각(`a,,b`, `a, ,b`)은 비어 있는 원소 하나입니다. 원소 타입이 그 값을 받아들이는지에 따라 결과가 갈립니다.
  - `string` 은 빈 문자열 원소로 읽습니다. `a,,b` 는 `a`, 빈 문자열, `b` 세 개입니다. 빈 문자열 원소를 막으려면 [`[RegularExpression(".+")]`](./02-attributes.md#attr-regularexpression) 를 함께 붙입니다.
  - 숫자, enum, 날짜처럼 빈 값을 읽을 수 없는 타입은 추출과 로드가 모두 실패합니다.
  - 원소가 nullable 이고 `[NullString("")]` 이면 `null` 원소로 읽습니다.
- 비어 있는 원소도 원소 하나로 셉니다. `[CountRange]` 의 개수에 들어가고, `FrozenSet<string>` 에서 `a,,,b` 는 빈 문자열이 두 번이라 중복입니다.
- 빈 셀은 원소 0개 컬렉션입니다.

빈 셀은 두 단계 모두 원소 0개 컬렉션입니다. 원소가 반드시 있어야 하는 컬렉션은 `[CountRange(1, n)]` 처럼 하한을 두어 추출·로드 양쪽에서 거부하게 합니다. 원소가 nullable 이고 `[NullString("")]` 인 경우에는 빈 셀이 `null` 원소 하나로 읽힙니다.

이 모드와 `[Length]` 는 함께 쓸 수 없습니다 (둘 중 하나만 골라야 합니다). 원소가 레코드인 컬렉션과 Dictionary (`FrozenDictionary`) 에는 적용되지 않습니다.

### 레코드 Array / Set

원소가 또 다른 레코드인 경우입니다. **다중 컬럼 방식만 가능** 합니다 (`[Length(n)]` 은 선택). 헤더는 `Col[i].Field1`, `Col[i].Field2`, ... 로 펼쳐집니다. 원소 레코드의 각 파라미터는 자기 타입의 규칙을 재귀적으로 따릅니다. 이 정도부터 헤더가 길어지므로 [3.2 표준 헤더 생성기](../03-usage/02-header-generator.md) 를 함께 쓰면 손으로 맞출 부담이 줄어듭니다.

```csharp
public sealed record SubjectScore(string Subject, int Score);

[StaticDataRecord("StudentReport", "Grades")]
public sealed partial record StudentRecord(
    int Id,
    string Name,
    [Length(3)] ImmutableArray<SubjectScore> Subjects);
```

표준 헤더:

```
Id    Name    Subjects[0].Subject    Subjects[0].Score    Subjects[1].Subject    Subjects[1].Score    Subjects[2].Subject    Subjects[2].Score
```

Excel 시트:

|       | **A** | **B**   | **C**                 | **D**               | **E**                 | **F**               | **G**                 | **H**               |
|-------|-------|---------|-----------------------|---------------------|-----------------------|---------------------|-----------------------|---------------------|
| **1** | Id    | Name    | Subjects[0].Subject   | Subjects[0].Score   | Subjects[1].Subject   | Subjects[1].Score   | Subjects[2].Subject   | Subjects[2].Score   |
| **2** | 1     | Alice   | Math                  | 90                  | English               | 85                  | Science               | 88                  |
| **3** | 2     | Bob     | Math                  | 70                  | English               | 95                  | Science               | 75                  |

### Dictionary (`FrozenDictionary`)

**다중 컬럼 방식만 사용 가능합니다 (`[Length(n)]` 은 선택).** [`[SingleColumnCollection]`](./02-attributes.md#attr-singlecolumncollection) 은 Dictionary 에 적용할 수 없습니다.

Dictionary 의 Value 는 **`[Key]` 가 정확히 하나 붙은 레코드** 여야 합니다. Dictionary 의 키는 Value 레코드의 `[Key]` 파라미터에서 추출됩니다. 그래서 헤더에는 별도 `Key` 컬럼이 없고, Value 레코드의 `[Key]` 파라미터 이름이 그 자리를 차지합니다.

#### Key 가 기본 타입 단일 값인 Dictionary

```csharp
public sealed record SubjectScore(
    [Key] string Subject,
    int Score);

[StaticDataRecord("StudentReport", "Grades")]
public sealed partial record StudentRecord(
    int Id,
    string Name,
    [Length(3)] FrozenDictionary<string, SubjectScore> Scores);
```

표준 헤더 (Value 의 `[Key]` 파라미터 이름 `Subject` 가 키 자리를 차지):

```
Id    Name    Scores[0].Subject    Scores[0].Score    Scores[1].Subject    Scores[1].Score    Scores[2].Subject    Scores[2].Score
```

Excel 시트:

|       | **A** | **B**   | **C**             | **D**           | **E**             | **F**           | **G**             | **H**           |
|-------|-------|---------|-------------------|-----------------|-------------------|-----------------|-------------------|-----------------|
| **1** | Id    | Name    | Scores[0].Subject | Scores[0].Score | Scores[1].Subject | Scores[1].Score | Scores[2].Subject | Scores[2].Score |
| **2** | 1     | Alice   | Math              | 90              | English           | 85              | Science           | 88              |
| **3** | 2     | Bob     | Math              | 70              | English           | 95              | Science           | 75              |

#### Key 가 레코드인 Dictionary

`CharId(int Value)` 같은 강타입 래퍼부터 여러 파라미터를 가진 레코드까지 Key 자리에 들어올 수 있습니다. 이때 **Key 의 타입과 Value 레코드의 `[Key]` 파라미터 타입이 같아야** 합니다 (다르면 빌드 시 `SDP0018`).

```csharp
public sealed record ItemKey(int Id, string Type);

public sealed record ItemStatus(
    [Key] ItemKey Key,
    int Level,
    int Power);

[StaticDataRecord("GameData", "Items")]
public sealed partial record InventoryRecord(
    [Length(2)] FrozenDictionary<ItemKey, ItemStatus> Inventory);
```

표준 헤더 (Value 의 `[Key]` 파라미터 이름 `Key` 가 자리잡고, 그 아래로 레코드가 펼쳐짐):

```
Inventory[0].Key.Id    Inventory[0].Key.Type    Inventory[0].Level    Inventory[0].Power    Inventory[1].Key.Id    Inventory[1].Key.Type    Inventory[1].Level    Inventory[1].Power
```

이 정도 헤더부터는 손으로 맞추기가 어려워지므로 [3.2 표준 헤더 생성기](../03-usage/02-header-generator.md) 가 사실상 필수입니다.

#### Key 타입 지원표

|Key 타입|지원|비고|
|-|-|-|
|기본 타입 단일 값 (`int`, `string`, `DateTime`, enum, ...)|O|`DateTime` 계열 (`DateTime`·`DateTimeOffset`·`DateOnly`·`TimeOnly`) / `TimeSpan` 은 [`[DateTimeFormat]`](./02-attributes.md#attr-datetimeformat) / [`[TimeSpanFormat]`](./02-attributes.md#attr-timespanformat) 필요. Dictionary 파라미터가 아니라 **Value 레코드의 `[Key]` 파라미터** 에 붙입니다 (키는 Value 레코드를 매핑한 뒤 그 `[Key]` 값에서 꺼내므로)|
|Nullable (`K?`)|X|Dictionary 의 Key 는 nullable 일 수 없음|
|레코드 (단일/다중 파라미터)|O|Value 의 `[Key]` 파라미터 타입과 동일한 레코드여야 함|

#### Value 타입 지원표

|Value 타입|지원|비고|
|-|-|-|
|레코드 (`[Key]` 가 정확히 하나)|O|`[Key]` 파라미터의 타입과 Dictionary 의 `K` 타입이 일치해야 함|
|Nullable 레코드 (`MyRecord?`)|X|컬렉션의 Value 자리에 nullable 을 허용하지 않음|

### 컬렉션 자체에 대한 제약

- **컬렉션 자체를 Nullable 로 선언할 수 없습니다.** `ImmutableArray<T>?`, `FrozenSet<T>?`, `FrozenDictionary<K, V>?` 는 모두 거부됩니다 (빌드 시 `SDP0008`). "원소가 없는 상태" 는 빈 컬렉션으로 표현합니다.

---

</br></br></br>

## 중첩 레코드

레코드의 파라미터가 또 다른 레코드일 수 있습니다. 이때 내부 레코드의 모든 파라미터는 이 문서에서 설명한 규칙을 재귀적으로 따릅니다.

```csharp
public sealed record Position(int X, int Y);

[StaticDataRecord("Spawn", "Spawns")]
public sealed partial record SpawnPointRecord(
    int Id,
    Position Point);
```

표준 헤더:

```
Id    Point.X    Point.Y
```

Excel 시트:

|       | **A** | **B**     | **C**     |
|-------|-------|-----------|-----------|
| **1** | Id    | Point.X   | Point.Y   |
| **2** | 1     | 10        | 20        |
| **3** | 2     | 30        | 40        |

내부 레코드의 각 파라미터가 자기 자리의 컬럼으로 펼쳐집니다. 펼쳐진 헤더가 길어지면 [3.2 표준 헤더 생성기](../03-usage/02-header-generator.md) 로 자동 조립할 수 있습니다.

- 사용 가능한 Attribute: [`[ColumnName]`](./02-attributes.md#attr-columnname) 으로 헤더 접두사를 바꿀 수 있습니다.
- **Nullable 레코드** (`Position?`) 는 쓸 수 없습니다. 파라미터가 하나뿐인 레코드 (강타입 래퍼) 만 [`[NullString]`](./02-attributes.md#attr-nullstring) 과 함께 nullable 로 선언할 수 있습니다 ([5.3 강타입 래퍼와 enum 키](./03-type-branding.md) 참조).
- 순환 참조 (레코드가 자기 자신을 직접/간접 포함) 도 거부됩니다.

---

[← 이전: 4.2 ExcelColumnExtractor](../04-cli-tools/02-column-extractor.md) | [목차](../README.md) | [다음: 5.2 Attribute 카탈로그 →](./02-attributes.md)

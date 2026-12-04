# 5.6 진단 코드 목록

[5.5 소스 제너레이터](./05-source-generator.md) 가 빌드 시점에 보고하는 진단의 전체 목록입니다. `SDP0027` 만 경고이고 나머지는 모두 오류 수준이며, 메시지에는 문제가 된 레코드, 파라미터, 타입 이름이 들어갑니다. 원본은 `Sdp.SourceGenerator/SdpDiagnostics.cs` 와 `AnalyzerReleases.Unshipped.md` 입니다.

## SDP00xx — 레코드와 Attribute

|코드|뜻|조치|
|-|-|-|
|`SDP0001`|`[StaticDataRecord]` 를 붙인 레코드가 `partial` 이 아니다|레코드 선언에 `partial` 을 붙인다|
|`SDP0002`|생성 대상 타입의 바깥 타입이 `partial` 이 아니다|바깥 class/record 에 `partial` 을 붙인다|
|`SDP0003`|레코드에 `[Key]` 가 둘 이상 있다|`[Key]` 를 하나만 남긴다|
|`SDP0004`|파라미터 타입 또는 Attribute 조합을 CSV 매퍼가 지원하지 않는다|[5.1 지원 타입](./01-schemata.md) 의 타입으로 바꾼다|
|`SDP0005`|`[CountRange]` 와 `[Length]` 가 함께 붙어 있다|둘 중 하나만 둔다|
|`SDP0006`|레코드, TableSet, ViewSet 에 주 생성자가 없다|`record X(...)` 형태의 주 생성자 하나로 선언한다|
|`SDP0007`|`[CountRange]` 가 `[SingleColumnCollection]` 없이 붙어 있다|`[SingleColumnCollection]` 을 함께 붙인다|
|`SDP0008`|컬렉션 파라미터 자체가 nullable 이다|`ImmutableArray<int>?` 대신 `ImmutableArray<int?>` 처럼 원소를 nullable 로 둔다|
|`SDP0009`|`FrozenDictionary` 에 `[SingleColumnCollection]` 이 붙어 있다|`[Length]` 로 바꾼다|
|`SDP0010`|`[Range]` 경계값이 파라미터 타입의 표현 범위를 벗어나거나, `typeof` 형태의 경계 문자열을 해당 타입·형식으로 파싱하지 못한다|경계값을 타입 범위 안으로 조정하거나 타입·형식에 맞게 고친다|
|`SDP0011`|`byte`·`sbyte`·`short`·`ushort`·`int`·`uint`·`float`·`double` 타입에 `typeof` 형식의 `[Range]` 를 썼다|`[Range(min, max)]` 숫자 형식으로 쓴다. `long`·`ulong`·`decimal` 은 두 형식 모두 허용된다|
|`SDP0012`|생성 대상(레코드·테이블·TableSet·매니저·뷰·ViewSet)이 제네릭이거나 제네릭 타입 안에 있다|제네릭을 제거한다|
|`SDP0013`|`[Length]` 와 `[SingleColumnCollection]` 이 함께 붙어 있다|둘 중 하나만 둔다|
|`SDP0014`|`[Length]` 값이 1 미만이다|1 이상으로 고친다|
|`SDP0015`|`[Range]` 또는 `[CountRange]` 의 최솟값이 최댓값보다 크다|순서를 바로잡는다|
|`SDP0016`|그 파라미터 타입에 적용할 수 없는 Attribute 가 붙어 있다 (강타입 래퍼 파라미터에 숫자 형태의 `[Range]` 나 `[RegularExpression]` 을 붙인 경우, nullable 이 아닌 파라미터에 `[NullString]` 을 붙인 경우, 비교할 수 없는 타입에 `[GreaterThan]` 등을 붙인 경우 포함)|[5.2 Attribute 카탈로그](./02-attributes.md) 의 대상 타입을 확인한다|
|`SDP0017`|`FrozenDictionary` value 레코드에 `[Key]` 가 정확히 하나가 아니다|value 레코드에 `[Key]` 하나를 둔다|
|`SDP0018`|`FrozenDictionary` 키 타입이 value 레코드의 `[Key]` 타입과 다르다|키 타입을 맞춘다|
|`SDP0019`|`[CountRange]` 경계값이 음수다|0 이상으로 고친다|
|`SDP0020`|Attribute 의 인자에 `null` 을 적었다 (`[NullString(null)]`, `[GreaterThan(null)]` 등)|`null` 대신 실제 값을 적는다|
|`SDP0021`|강타입 래퍼의 내부 파라미터가 nullable 이다|내부 파라미터의 `?` 를 지우고, 값이 없을 수 있는 자리에 강타입 래퍼의 `?` 와 `[NullString]` 을 붙인다 ([5.3 강타입 래퍼와 enum 키](./03-type-branding.md))|
|`SDP0022`|`[Key]` 가 붙은 파라미터가 nullable 이다|타입의 `?` 를 지운다|
|`SDP0023`|`[GreaterThan]` 등 비교 Attribute 가 가리킨 이름이 같은 레코드의 파라미터가 아니다|같은 레코드의 파라미터 이름을 `nameof` 로 적는다|
|`SDP0024`|비교 Attribute 가 붙은 파라미터와 가리킨 파라미터의 타입이 다르다|두 파라미터의 타입을 맞춘다|
|`SDP0025`|비교 Attribute 가 가리킨 파라미터가 컬렉션이거나 `[Ignore]` 가 붙어 있다|단일 값 컬럼을 가리킨다|
|`SDP0026`|비교 Attribute 가 자기 자신을 가리킨다|다른 파라미터를 가리킨다|
|`SDP0027`|(경고) 두 파라미터가 서로를 가리키며 같은 비교를 적었다. 예: `[LessThan(nameof(B))] A` 와 `[GreaterThan(nameof(A))] B`|한쪽의 Attribute 를 지운다|
|`SDP0028`|`[Interval]` 이 가리킨 이름이 그 레코드의 파라미터가 아니거나 `[Ignore]` 가 붙어 있다|레코드의 파라미터 이름을 `nameof` 로 적는다|
|`SDP0029`|`[Interval]` 의 시작과 끝이 타입이 같은 숫자, `char`, 날짜, 시간, `enum` 파라미터가 아니거나 시작이 nullable 이다|두 파라미터의 타입을 맞추고 시작의 `?` 를 지운다|
|`SDP0030`|`[Interval]` 의 `GroupBy` 파라미터가 nullable 이거나 컬렉션, 값이 여럿인 레코드다|nullable 이 아닌 단일 값 파라미터를 가리킨다|
|`SDP0031`|정수가 아닌 타입에 `EndInclusive = true` 와 `AllowGap = false` 를 함께 썼다|끝을 포함하지 않는 구간으로 바꾸거나 정수 타입을 쓴다|
|`SDP0032`|`[Interval]` 의 시작과 끝이 같은 파라미터다|서로 다른 파라미터를 가리킨다|
|`SDP0033`|파라미터 타입으로 쓴 레코드에 `[Ignore]` 가 아닌 파라미터가 없다 (컬렉션의 원소, `FrozenDictionary` 의 value 로 쓴 경우와 `record Slot;` 처럼 괄호 없이 선언한 레코드 포함)|그 레코드에 읽을 파라미터를 선언하거나 그 레코드를 쓰는 파라미터를 지운다|

</br></br></br>

## SDP02xx — TableSet, 테이블, 매니저, 외래 키

|코드|뜻|조치|
|-|-|-|
|`SDP0202`|TableSet record 가 `partial` 이 아니다|`partial` 을 붙인다|
|`SDP0203`|`StaticDataTable` 을 상속한 타입이 `partial` 이 아니다|`partial` 을 붙인다|
|`SDP0204`|같은 파라미터에 `[ForeignKey]` 와 `[SwitchForeignKey]` 가 함께 붙어 있다|하나만 남긴다|
|`SDP0205`|외래 키 타겟으로 지정한 이름이 TableSet 파라미터에 없거나, 그 파라미터의 테이블에서 레코드 타입을 해석하지 못한다|TableSet 파라미터 이름과 맞춘다|
|`SDP0206`|외래 키 타겟 컬럼이 타겟 레코드에 없다|레코드 파라미터 이름과 맞춘다|
|`SDP0207`|외래 키 타겟 컬럼이 `[SingleColumnCollection]` 이다|단일 값 컬럼을 타겟으로 지정한다|
|`SDP0208`|`[SwitchForeignKey]` 의 조건 (컬럼, 값) 조합이 중복된다|중복 분기를 제거한다|
|`SDP0209`|`[SwitchForeignKey]` 의 조건 컬럼이 같은 레코드에 없다 (중첩 레코드 안에 붙였다면 그 중첩 레코드)|조건 컬럼 이름을 맞춘다. 바깥 레코드의 컬럼은 조건으로 쓸 수 없으므로 조건 컬럼을 같은 레코드 안에 둔다|
|`SDP0210`|한 파라미터의 `[SwitchForeignKey]` 들이 서로 다른 조건 컬럼을 쓴다|같은 조건 컬럼으로 통일한다|
|`SDP0211`|외래 키 참조 값의 타입이 타겟 컬럼 타입과 다르다 (컬렉션 참조는 원소 타입 기준)|타입을 맞춘다. 참조 컬럼이 `int?` 이고 타겟이 `int` 이면 허용되지만, 참조 컬럼이 `int` 이고 타겟이 `int?` 이면 이 진단이다. Dictionary 나 원소가 레코드인 컬렉션은 참조 컬럼이 될 수 없다|
|`SDP0212`|enum 조건 컬럼에 대해 `[SwitchForeignKey]` 조건값이 멤버 이름도 아니고 enum 의 기반 타입으로 읽히는 정수도 아니다|멤버 이름 하나 또는 정수 값으로 고친다. `"Read, Write"` 같은 조합은 `[Flags]` enum 이어도 받지 않는다|
|`SDP0213`|TableSet 파라미터가 `StaticDataTable` 을 상속한 타입이 아니다|테이블 타입으로 바꾼다|
|`SDP0214`|외래 키 타겟 컬럼이 컬렉션 타입이다|단일 값 컬럼을 타겟으로 지정한다|
|`SDP0215`|테이블의 레코드 타입에 `[StaticDataRecord]` 가 없다|레코드에 `[StaticDataRecord]` 를 붙인다|
|`SDP0216`|TableSet 이 매니저와 같은 프로젝트에 선언된 record 가 아니다|매니저와 같은 프로젝트에 record 로 선언한다|
|`SDP0217`|TableSet 파라미터의 테이블 타입이 매니저와 같은 프로젝트에 없다|테이블을 같은 프로젝트에 선언한다|
|`SDP0218`|매니저의 타입 인자가 타입 파라미터다|닫힌 타입으로 직접 상속한다|
|`SDP0219`|`StaticDataManager` 를 상속한 타입이 `partial` 이 아니다|`partial` 을 붙인다|
|`SDP0220`|정수 조건 컬럼에 대해 `[SwitchForeignKey]` 조건값을 정수로 해석할 수 없거나 조건 컬럼 타입의 범위를 벗어난다|그 타입의 범위 안에 드는 정수로 고친다|
|`SDP0221`|bool 조건 컬럼에 대해 `[SwitchForeignKey]` 조건값을 bool 로 해석할 수 없다|`true` / `false` 로 고친다|
|`SDP0222`|char 조건 컬럼에 대해 `[SwitchForeignKey]` 조건값이 한 글자가 아니다|한 글자로 고친다|
|`SDP0223`|Guid 조건 컬럼에 대해 `[SwitchForeignKey]` 조건값을 Guid 로 해석할 수 없다|Guid 형식으로 고친다|
|`SDP0224`|`[SwitchForeignKey]` 조건 컬럼이 컬렉션 타입이다|단일 값 컬럼을 조건으로 쓴다|
|`SDP0225`|`[SwitchForeignKey]` 조건값이 형식만 다른 같은 값으로 중복된다 (예: `1` 과 `01`)|중복 분기를 제거한다|
|`SDP0227`|`[SwitchForeignKey]` 조건 컬럼이 단일 값 타입이 아니다 (강타입 래퍼, 중첩 레코드 등)|단일 값 컬럼을 조건으로 쓴다|
|`SDP0228`|실수·날짜·시간 조건 컬럼에 대해 `[SwitchForeignKey]` 조건값을 그 타입의 값으로 해석할 수 없다 (날짜·시간 컬럼에 형식 Attribute 가 없는 경우 포함). string 조건 컬럼에서는 나지 않는다|조건값을 고친다. 날짜·시간은 조건 컬럼의 `[DateTimeFormat]` / `[TimeSpanFormat]` 과 같은 형식으로 적는다|
|`SDP0229`|강타입 래퍼의 안쪽 파라미터에 `[ForeignKey]` 또는 `[SwitchForeignKey]` 가 붙어 있다|안쪽의 Attribute 를 지우고, 그 강타입 래퍼로 선언한 파라미터 중 검사가 필요한 곳 앞에 붙인다 ([5.3](./03-type-branding.md))|
|`SDP0230`|`[Ignore]` 파라미터에 `[ForeignKey]` 또는 `[SwitchForeignKey]` 가 붙어 있다. 읽을 값이 없어 검사할 수 없다|`[Ignore]` 를 지우거나 외래 키 Attribute 를 지운다|
|`SDP0231`|TableSet 파라미터가 nullable 이다|non-nullable 로 선언한다. 로드하지 않을 테이블은 선언에서 뺀다|

</br></br></br>

## SDP03xx — ViewSet 과 뷰

|코드|뜻|조치|
|-|-|-|
|`SDP0301`|ViewSet record 가 `partial` 이 아니다|`partial` 을 붙인다|
|`SDP0302`|ViewSet 파라미터가 nullable 이다|non-nullable 로 선언한다|
|`SDP0303`|`StaticDataView` 를 상속한 타입이 `partial` 이 아니다|`partial` 을 붙인다|
|`SDP0304`|뷰에 TableSet 하나만 받는 단일 생성자가 없다|`View(TableSet tables)` 생성자 하나만 둔다|
|`SDP0305`|ViewSet 파라미터가 `StaticDataView` 를 상속한 타입이 아니다|뷰 타입으로 바꾼다|
|`SDP0306`|ViewSet 이 매니저와 같은 프로젝트에 선언된 record 가 아니다|매니저와 같은 프로젝트에 record 로 선언한다|
|`SDP0307`|서로 다른 TableSet 을 쓰는 매니저들이 같은 ViewSet 을 공유한다|매니저마다 ViewSet 을 따로 둔다|
|`SDP0308`|뷰의 `StaticDataView<T>` 의 T 가 매니저의 TableSet 과 다르다|매니저의 TableSet 을 타입 인자로 쓴다|
|`SDP0309`|ViewSet 파라미터의 뷰 타입이 매니저와 같은 프로젝트에 없다|뷰를 같은 프로젝트에 선언한다|

---

[← 이전: 5.5 소스 제너레이터](./05-source-generator.md) | [목차](../README.md) | [다음: 6. 라이선스 →](../06-license.md)

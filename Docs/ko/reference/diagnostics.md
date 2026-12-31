# 진단 코드

프로젝트를 빌드할 때 소스 제너레이터가 선언을 검사해 내는 진단의 목록입니다. 빌드가 `SDP` 로 시작하는 오류로 멈추면 이 문서에서 번호를 찾아 뜻과 고치는 방법을 확인합니다.

- 진단은 `SDP0001` 처럼 `SDP` 와 숫자 네 자리로 된 번호를 가집니다.
- `SDP0027` 과 `SDP0036` 은 경고이고 나머지는 모두 오류입니다. 오류가 하나라도 있으면 프로젝트 빌드가 멈춥니다.
- 진단 문구는 OS 의 표시 언어를 따릅니다. 한국어, 영어, 일본어, 중국어(간체, 번체)로 나오고 그 밖의 언어에서는 영문으로 나옵니다. 유니티 콘솔에는 OS 의 언어와 상관없이 영문으로 나옵니다.
- 진단은 선언만 보고 냅니다. Excel 이나 CSV 가 없어도 나옵니다. 데이터의 오류는 CSV 를 추출할 때와 로드할 때 알립니다. [유효성 검사](./validation.md) 에서 설명합니다.

|번호|대상|
|-|-|
|`SDP0001` 부터 `SDP0037`|[레코드](#레코드-sdp0001-부터-sdp0037)|
|`SDP0202` 부터 `SDP0233`|[테이블, TableSet, StaticDataManager, 외래 키](#테이블-tableset-staticdatamanager-외래-키-sdp0202-부터-sdp0233)|
|`SDP0301` 부터 `SDP0309`|[뷰와 ViewSet](#뷰와-viewset-sdp0301-부터-sdp0309)|

## 레코드 (SDP0001 부터 SDP0037)

레코드의 진단은 고칠 자리를 가리킵니다. 편집기의 밑줄과 빌드 출력의 줄 번호가 그 자리입니다.

|진단|가리키는 자리|
|-|-|
|`SDP0001`, `SDP0004`, `SDP0006`, `SDP0012`, `SDP0035`|레코드의 이름|
|`SDP0002`|바깥 타입의 이름|
|`SDP0003`|둘째 `[Key]` 파라미터|
|`SDP0028` 부터 `SDP0032`|`[Interval]`|
|그 밖의 진단|틀린 파라미터|

- 중첩 레코드 안의 파라미터가 틀렸으면 `[StaticDataRecord]` 를 붙인 레코드에서 그 중첩 레코드를 받는 파라미터를 가리킵니다. `Position Pos` 의 `Position` 안에 틀린 `[Range]` 가 있으면 `Pos` 를 가리킵니다.

### 선언의 모양

`SDP0002`, `SDP0006`, `SDP0012` 는 레코드가 아닌 선언에서도 납니다.

|코드|뜻|고치는 방법|
|-|-|-|
|`SDP0001`|`[StaticDataRecord]` 를 붙인 레코드에 `partial` 이 없습니다|`sealed partial record` 로 선언합니다|
|`SDP0002`|레코드, 테이블, 뷰, TableSet, ViewSet, `StaticDataManager` 를 상속한 타입을 감싼 바깥 타입에 `partial` 이 없습니다|바깥 타입에도 `partial` 을 붙입니다|
|`SDP0006`|레코드, TableSet, ViewSet 에 primary 생성자가 없습니다. `record X;` 처럼 괄호 없이 선언한 경우입니다|파라미터를 `record X(...)` 의 괄호 안에 선언합니다|
|`SDP0012`|레코드, 테이블, 뷰, TableSet, ViewSet, `StaticDataManager` 를 상속한 타입이 제네릭이거나 제네릭 타입 안에 선언되어 있습니다|타입 파라미터를 빼고 제네릭 타입 밖에 선언합니다|
|`SDP0035`|`[StaticDataRecord]` 를 붙인 레코드에 `sealed` 가 없습니다|`sealed partial record` 로 선언합니다|

### 파라미터의 타입

|코드|뜻|고치는 방법|
|-|-|-|
|`SDP0003`|한 레코드의 여러 파라미터에 `[Key]` 를 붙였습니다|`[Key]` 를 파라미터 하나에만 남깁니다|
|`SDP0004`|파라미터의 타입이나 Attribute 의 조합을 CSV 에서 읽는 코드로 만들 수 없습니다|[지원 타입](./types/single-values.md) 에 있는 타입으로 바꿉니다. 날짜와 시각 타입에는 형식 Attribute 를, nullable 파라미터에는 `[NullString]` 을 붙입니다. 그 타입에 붙일 수 없는 Attribute 는 지웁니다|
|`SDP0008`|컬렉션 파라미터를 nullable 로 선언했습니다|컬렉션 뒤의 `?` 를 지웁니다. 값이 없을 수 있다면 원소를 nullable 로 선언합니다|
|`SDP0009`|`FrozenDictionary` 파라미터에 `[SingleColumnCollection]` 을 붙였습니다|`[SingleColumnCollection]` 을 지웁니다|
|`SDP0017`|`FrozenDictionary` 의 값인 레코드에 `[Key]` 를 붙인 파라미터가 없거나 둘 이상입니다|값 레코드의 파라미터 하나에만 `[Key]` 를 붙입니다|
|`SDP0018`|`FrozenDictionary` 의 키 타입이 값 레코드의 `[Key]` 파라미터의 타입과 다릅니다|두 타입을 같게 맞춥니다|
|`SDP0021`|강타입 래퍼가 감싼 안쪽 파라미터의 타입이 nullable 입니다|안쪽의 `?` 를 지웁니다. 값이 없을 수 있는 자리는 래퍼 타입에 `?` 를 붙여 선언하고 `[NullString]` 을 붙입니다|
|`SDP0022`|`[Key]` 를 붙인 파라미터가 nullable 입니다|타입의 `?` 를 지웁니다|
|`SDP0033`|파라미터의 타입으로 쓴 레코드에 `[Ignore]` 가 아닌 파라미터가 하나도 없습니다|그 레코드에 파라미터를 선언하거나 `[Ignore]` 를 지웁니다|
|`SDP0036`|경고입니다. 한 파라미터에 `[Key]` 와 `[Ignore]` 를 함께 붙였습니다. 시트의 값을 읽지 않아 모든 행의 키가 기본값이 됩니다|둘 중 하나를 지웁니다|
|`SDP0037`|`[Key]` 를 붙인 파라미터의 enum 에 값이 없는 멤버가 있습니다. 강타입 래퍼가 감싼 enum 도 해당합니다. 다른 어셈블리에 선언한 enum 에는 나지 않습니다. enum 키는 시트에 숫자로 적을 수 있어 멤버를 추가하거나 순서를 바꾸면 그 숫자가 가리키는 멤버가 달라집니다|`Fireball = 1001` 처럼 멤버마다 값을 적습니다|

### Attribute 의 인자와 대상

|코드|뜻|고치는 방법|
|-|-|-|
|`SDP0010`|`[Range]` 의 경계가 파라미터 타입의 범위를 벗어났거나, 문자열 형태로 적은 경계를 그 타입의 값으로 읽을 수 없습니다. 경계에 `null` 을 적었을 때도 나옵니다|경계를 타입의 범위 안의 값으로 고칩니다. 날짜와 시간의 경계는 형식 Attribute 에 적은 형식으로 적습니다|
|`SDP0011`|숫자로 적을 수 있는 타입의 `[Range]` 를 문자열 형태로 적었습니다. `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `float`, `double` 이 해당합니다|진단이 알려 주는 숫자 형태로 고칩니다|
|`SDP0014`|`[Length]` 에 적은 개수가 1 보다 작습니다. 범위로 적었다면 최대 개수가 1 보다 작습니다|1 이상으로 고칩니다|
|`SDP0015`|`[Range]` 나 `[Length]` 의 최솟값이 최댓값보다 큽니다|두 값의 순서를 바로잡습니다|
|`SDP0016`|Attribute 를 붙일 수 없는 타입의 파라미터에 붙였습니다|Attribute 를 지우거나 파라미터의 타입을 바꿉니다. 붙일 수 있는 타입은 각 Attribute 문서의 규칙에 있습니다|
|`SDP0019`|`[Length]` 의 최소 개수가 0 보다 작습니다|0 이상으로 고칩니다|
|`SDP0020`|Attribute 의 인자에 `null` 을 적었습니다|`null` 이 아닌 값을 적습니다|
|`SDP0034`|`[Length]` 의 최소와 최대가 같습니다|`[Length(3, 3)]` 대신 `[Length(3)]` 으로 적습니다|

### 두 컬럼을 비교하는 Attribute

|코드|뜻|고치는 방법|
|-|-|-|
|`SDP0023`|비교 Attribute 가 가리키는 이름이 같은 레코드의 파라미터가 아닙니다|같은 레코드에 있는 파라미터의 이름을 적습니다|
|`SDP0024`|비교하는 두 파라미터의 타입이 다릅니다|두 파라미터의 타입을 같게 맞춥니다|
|`SDP0025`|비교 Attribute 가 가리키는 파라미터가 컬렉션이거나 `[Ignore]` 가 붙어 있습니다|단일 값이고 `[Ignore]` 가 없는 파라미터를 가리킵니다|
|`SDP0026`|비교 Attribute 가 자기 자신을 가리킵니다|다른 파라미터의 이름을 적습니다|
|`SDP0027`|경고입니다. 같은 비교를 두 파라미터 양쪽에 선언했습니다|한쪽의 Attribute 를 지웁니다|

비교 Attribute 의 종류는 [두 컬럼을 비교하는 Attribute](./attributes/comparison.md) 에서 설명합니다.

### `[Interval]`

|코드|뜻|고치는 방법|
|-|-|-|
|`SDP0028`|`[Interval]` 에 적은 시작, 끝, `GroupBy` 의 이름이 그 레코드의 파라미터가 아니거나 `[Ignore]` 가 붙은 파라미터입니다|그 레코드에 있고 `[Ignore]` 가 없는 파라미터의 이름을 적습니다|
|`SDP0029`|시작과 끝 컬럼의 타입이 다르거나, 순서를 비교할 수 없는 타입이거나, 시작 컬럼이 nullable 입니다|두 컬럼을 같은 타입의 숫자, `char`, 날짜, 시간, enum 으로 선언하고 시작 컬럼의 `?` 를 지웁니다|
|`SDP0030`|`GroupBy` 컬럼이 단일 값이 아니거나 nullable 입니다|단일 값이고 nullable 이 아닌 컬럼을 적습니다|
|`SDP0031`|정수가 아닌 타입에서 `EndInclusive = true` 와 `AllowGap = false` 를 함께 썼습니다|둘 중 하나를 바꾸거나 컬럼을 정수 타입으로 선언합니다|
|`SDP0032`|시작과 끝에 같은 컬럼을 적었습니다|서로 다른 컬럼을 적습니다|

## 테이블, TableSet, StaticDataManager, 외래 키 (SDP0202 부터 SDP0233)

### 테이블, TableSet, StaticDataManager

|코드|뜻|고치는 방법|
|-|-|-|
|`SDP0202`|TableSet 에 `partial` 이 없습니다|`partial record` 로 선언합니다|
|`SDP0203`|`StaticDataTable` 을 상속한 테이블에 `partial` 이 없습니다|`partial class` 로 선언합니다|
|`SDP0213`|TableSet 의 파라미터 타입이 `StaticDataTable` 을 상속한 타입이 아닙니다|TableSet 에는 테이블만 적습니다|
|`SDP0215`|테이블의 타입 인자로 적은 레코드에 `[StaticDataRecord]` 가 없습니다|그 레코드에 `[StaticDataRecord]` 를 붙입니다|
|`SDP0216`|TableSet 이 이 프로젝트에 선언된 record 가 아닙니다|TableSet 을 `StaticDataManager` 를 상속한 타입과 같은 프로젝트에 record 로 선언합니다|
|`SDP0217`|TableSet 에 적은 테이블이 이 프로젝트에 선언되어 있지 않습니다|테이블을 TableSet 과 같은 프로젝트에 선언합니다|
|`SDP0218`|`StaticDataManager` 의 타입 인자에 타입 파라미터를 적었습니다|TableSet 과 ViewSet 의 타입을 직접 적어 상속합니다|
|`SDP0219`|`StaticDataManager` 를 상속한 타입에 `partial` 이 없습니다|`partial class` 로 선언합니다|
|`SDP0231`|TableSet 의 파라미터를 nullable 로 선언했습니다|타입의 `?` 를 지웁니다|
|`SDP0232`|테이블이 `StaticDataTable` 을 다른 클래스를 거쳐 상속합니다|`StaticDataTable` 을 직접 상속합니다|

### `[ForeignKey]`

`SDP0205`, `SDP0206`, `SDP0207`, `SDP0211`, `SDP0214`, `SDP0233` 은 `[SwitchForeignKey]` 가 가리키는 대상에서도 납니다.

|코드|뜻|고치는 방법|
|-|-|-|
|`SDP0204`|한 파라미터에 `[ForeignKey]` 와 `[SwitchForeignKey]` 를 함께 붙였습니다|둘 중 하나만 남깁니다|
|`SDP0205`|외래 키가 가리키는 테이블의 이름이 TableSet 의 파라미터에 없습니다|테이블의 타입 이름이 아니라 TableSet 의 파라미터 이름을 적습니다. 가리키는 테이블이 TableSet 에 없다면 추가합니다|
|`SDP0206`|외래 키가 가리키는 컬럼의 이름이 대상 레코드의 파라미터에 없습니다|대상 레코드에 있는 파라미터의 이름을 적습니다|
|`SDP0207`|외래 키가 가리키는 컬럼에 `[SingleColumnCollection]` 이 붙어 있습니다|단일 값 컬럼을 가리킵니다|
|`SDP0211`|외래 키 컬럼의 타입이 대상 컬럼의 타입과 맞지 않습니다. `[ForeignKey]` 를 붙인 nullable 이 아닌 컬럼이 nullable 컬럼을 가리키는 경우도 해당합니다|두 컬럼의 타입을 맞춥니다|
|`SDP0214`|외래 키가 가리키는 컬럼이 컬렉션입니다|단일 값 컬럼을 가리킵니다|
|`SDP0229`|강타입 래퍼의 안쪽 파라미터에 `[ForeignKey]` 나 `[SwitchForeignKey]` 를 붙였습니다. 이 자리의 Attribute 는 검사되지 않습니다|안쪽에서 지우고 그 래퍼 타입으로 선언한 파라미터 가운데 검사가 필요한 곳에 붙입니다|
|`SDP0230`|`[Ignore]` 를 붙인 파라미터에 `[ForeignKey]` 나 `[SwitchForeignKey]` 를 붙였습니다|둘 중 하나를 지웁니다|
|`SDP0233`|숫자 컬럼의 외래 키가 가리키는 enum 컬럼에 값이 없는 멤버가 있습니다. 이 외래 키는 enum 을 숫자로 가리켜 멤버를 추가하거나 순서를 바꾸면 그 숫자가 가리키는 멤버가 달라집니다. 가리키는 컬럼에 `[Key]` 가 있으면 `SDP0037` 이 대신 납니다. `string` 컬럼의 외래 키는 키가 아닌 enum 컬럼을 멤버 이름으로만 가리켜 해당하지 않습니다. 다른 어셈블리에 선언한 enum 에는 나지 않습니다|`Fireball = 1001` 처럼 멤버마다 값을 적습니다|

### `[SwitchForeignKey]`

|코드|뜻|고치는 방법|
|-|-|-|
|`SDP0208`|한 파라미터에 조건 컬럼과 조건 값이 같은 `[SwitchForeignKey]` 가 둘 이상 있습니다|겹치는 선언을 하나만 남깁니다|
|`SDP0209`|조건 컬럼의 이름이 이 레코드의 파라미터에 없습니다|같은 레코드에 있는 파라미터의 이름을 적습니다|
|`SDP0210`|한 파라미터에 붙인 `[SwitchForeignKey]` 들의 조건 컬럼이 서로 다릅니다|모두 같은 조건 컬럼을 적습니다|
|`SDP0212`|조건 컬럼이 enum 인데 조건 값이 그 enum 의 멤버 이름도 아니고 enum 의 기반 타입의 정수로도 읽을 수 없습니다|enum 의 멤버 이름이나 멤버의 숫자 값을 적습니다|
|`SDP0220`|조건 컬럼이 정수 타입인데 조건 값을 그 타입의 값으로 읽을 수 없습니다|그 타입의 범위 안의 정수를 적습니다|
|`SDP0221`|조건 컬럼이 `bool` 인데 조건 값을 `bool` 로 읽을 수 없습니다|`true` 나 `false` 를 적습니다|
|`SDP0222`|조건 컬럼이 `char` 인데 조건 값이 한 글자가 아닙니다|한 글자를 적습니다|
|`SDP0223`|조건 컬럼이 `Guid` 인데 조건 값을 `Guid` 로 읽을 수 없습니다|`Guid` 형식의 값을 적습니다|
|`SDP0224`|조건 컬럼이 컬렉션입니다|단일 값 컬럼을 조건 컬럼으로 적습니다|
|`SDP0225`|적은 글자는 다르지만 같은 값으로 읽히는 조건 값이 둘 있습니다|겹치는 선언을 하나만 남깁니다|
|`SDP0227`|조건 컬럼이 중첩 레코드나 강타입 래퍼입니다|기본 타입이나 enum 으로 선언한 컬럼을 조건 컬럼으로 적습니다|
|`SDP0228`|조건 값을 조건 컬럼의 타입으로 읽을 수 없습니다. 날짜, 시간 같은 타입이 해당합니다|조건 컬럼의 타입에 맞는 값을 적습니다. 날짜와 시간은 조건 컬럼의 형식 Attribute 와 같은 형식으로 적습니다|

`SDP0212`, `SDP0220` 부터 `SDP0223`, `SDP0228` 은 로드할 때 조건 값이 어느 행의 조건 컬럼 값과도 맞지 않는 선언을 미리 막습니다.

## 뷰와 ViewSet (SDP0301 부터 SDP0309)

|코드|뜻|고치는 방법|
|-|-|-|
|`SDP0301`|ViewSet 에 `partial` 이 없습니다|`partial record` 로 선언합니다|
|`SDP0302`|ViewSet 의 파라미터를 nullable 로 선언했습니다|타입의 `?` 를 지웁니다|
|`SDP0303`|`StaticDataView` 를 상속한 뷰에 `partial` 이 없습니다|`partial class` 로 선언합니다|
|`SDP0304`|뷰의 생성자가 TableSet 하나를 받는 것 하나가 아닙니다|TableSet 하나를 받는 생성자 하나만 둡니다|
|`SDP0305`|ViewSet 의 파라미터 타입이 `StaticDataView` 를 상속한 타입이 아닙니다|ViewSet 에는 뷰만 적습니다|
|`SDP0306`|ViewSet 이 이 프로젝트에 선언된 record 가 아닙니다|ViewSet 을 `StaticDataManager` 를 상속한 타입과 같은 프로젝트에 record 로 선언합니다|
|`SDP0307`|서로 다른 TableSet 을 쓰는 `StaticDataManager` 들이 같은 ViewSet 을 씁니다|TableSet 마다 ViewSet 을 따로 선언합니다|
|`SDP0308`|ViewSet 에 적은 뷰의 타입 인자가 `StaticDataManager` 의 TableSet 과 다릅니다|뷰가 상속하는 `StaticDataView` 의 타입 인자를 그 TableSet 으로 맞춥니다|
|`SDP0309`|ViewSet 에 적은 뷰가 이 프로젝트에 선언되어 있지 않습니다|뷰를 ViewSet 과 같은 프로젝트에 선언합니다|

## 함께 읽을 것

- 레코드와 테이블의 선언 규칙은 [레코드와 테이블 추가](../guide-code/01-record-and-table.md) 에서 설명합니다.
- 외래 키의 선언 규칙은 [테이블 사이의 참조 검증](../guide-code/02-foreign-keys.md) 에서 설명합니다.
- TableSet 과 `StaticDataManager` 의 선언은 [로드 및 조회](../guide-code/03-load.md#staticdatamanager-와-tableset) 에서 설명합니다.
- 뷰와 ViewSet 의 선언 규칙은 [뷰 정의](../guide-code/04-views.md) 에서 설명합니다.
- 소스 제너레이터가 생성하는 코드는 [소스 제너레이터](./source-generator.md) 에서 설명합니다.
- 프로젝트 빌드, CSV 추출, 로드에서 하는 검사의 전체 목록은 [유효성 검사](./validation.md) 에서 설명합니다.

---

[목차](../README.md)

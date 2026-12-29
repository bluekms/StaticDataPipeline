# 유효성 검사

Sdp 는 [오류가 있다면 가장 이른 시점에 알립니다](../02-introduction.md#오류가-있다면-가장-이른-시점에-알립니다). 검사는 프로젝트를 빌드할 때, CSV 를 추출할 때, 데이터를 로드할 때 세 번 일어납니다. 이 문서는 시점마다 무엇을 검사하는지와 검증을 직접 추가하는 방법을 정리합니다.

## 검사하는 시점

|시점|실행|검사|실패 결과|
|-|-|-|-|
|프로젝트 빌드|`dotnet build`|레코드, 테이블, TableSet, 뷰, ViewSet 의 선언|`SDP` 로 시작하는 오류로 빌드가 멈춥니다|
|CSV 추출|`ExcelColumnExtractor`|시트의 헤더와 셀 값|오류를 출력하고 종료 코드 `1` 을 반환합니다. CSV 는 하나도 쓰지 않습니다|
|로드|`LoadAsync`|CSV 의 값, 외래 키, 직접 적은 `Validate`|예외를 던집니다. `Current` 는 바뀌지 않습니다|

세 검사를 차례로 자동 실행하는 방법은 [빌드 파이프라인 구성 방법](../guide-code/05-build-pipeline.md) 에서 설명합니다.

## 프로젝트 빌드

소스 제너레이터가 선언을 검사합니다. Excel 이나 CSV 가 없어도 실행됩니다.

|대상|검사|
|-|-|
|레코드|<ul><li>`sealed partial record` 로 선언했는지</li><li>파라미터의 타입을 지원하는지</li><li>Attribute 를 그 타입에 붙일 수 있는지</li><li>Attribute 의 인자가 맞는지. `[Range]` 의 경계, `[Length]` 의 개수</li><li>`[Key]` 를 둘 이상의 파라미터에 붙이지 않았는지, `[Key]` 를 붙인 파라미터가 nullable 이 아닌지</li><li>두 컬럼을 비교하는 Attribute 와 `[Interval]` 이 가리키는 컬럼이 있고 타입이 맞는지</li></ul>|
|외래 키|<ul><li>가리키는 테이블과 컬럼이 있는지</li><li>두 컬럼의 타입이 맞는지</li><li>`[SwitchForeignKey]` 의 조건 컬럼과 조건 값이 맞는지</li></ul>|
|테이블, TableSet, `StaticDataManager` 를 상속한 타입|<ul><li>`partial` 로 선언했는지</li><li>테이블이 `StaticDataTable` 을 직접 상속하는지</li><li>TableSet 의 파라미터가 테이블이고 nullable 이 아닌지</li><li>같은 프로젝트에 선언했는지</li></ul>|
|뷰, ViewSet|<ul><li>`partial` 로 선언했는지</li><li>뷰에 TableSet 하나를 받는 생성자 하나만 있는지</li><li>뷰의 TableSet 이 `StaticDataManager` 의 TableSet 과 같은지</li></ul>|

오류마다 번호가 있습니다. 번호별 뜻과 고치는 방법은 [진단 코드](./diagnostics.md) 에서 설명합니다.

## CSV 추출

추출기는 레코드 `.cs` 파일과 Excel 파일을 읽어 다음을 검사합니다.

|대상|검사|
|-|-|
|레코드 선언|추출기도 레코드의 타입과 Attribute 를 검사합니다. 오류가 레코드를 가리키면 시트에서 고칠 것이 없습니다|
|Excel 파일과 시트|<ul><li>레코드에 적은 Excel 파일과 시트가 있는지</li><li>시트가 숨겨져 있지 않은지</li></ul>|
|헤더|<ul><li>레코드의 컬럼이 시트에 모두 있는지. 대소문자까지 봅니다</li><li>같은 헤더가 두 번 있지 않은지</li><li>컬렉션 헤더의 번호가 0 부터 이어지는지, `[Length]` 로 선언한 개수 안인지</li></ul>|
|셀|<ul><li>레코드의 컬럼에 수식이 없는지</li><li>값을 파라미터의 타입으로 읽을 수 있는지</li><li>enum 의 멤버 이름인지. [숫자를 적을 수 있는 컬럼](./types/strongly-typed-wrappers.md#컬럼마다-적을-수-있는-값) 은 기반 타입의 정수인지도 봅니다</li><li>날짜와 시간이 선언한 형식에 맞는지</li></ul>|
|Attribute 로 선언한 조건|<ul><li>`[Range]`, `[RegularExpression]`</li><li>두 컬럼을 비교하는 Attribute</li><li>`[Interval]`</li><li>한 셀에 이어 적은 컬렉션의 원소 개수(`[Length]`)</li></ul>|
|중복|<ul><li>`[Key]` 를 붙인 컬럼의 값이 행마다 다른지</li><li>`FrozenSet` 의 원소와 `FrozenDictionary` 의 키가 한 행 안에서 겹치지 않는지</li></ul>|

- 추출기는 헤더, 수식, 셀 값, 키 중복을 끊지 않고 검사하고 찾은 오류를 모두 알립니다. 한 시트 안에서는 셀 값의 오류가 행, 컬럼 순으로 먼저 나오고 키 중복이 그 뒤에 나옵니다.
- 컬렉션이나 중첩 레코드처럼 셀을 여러 개 쓰는 컬럼도 틀린 셀마다 알립니다.
- 헤더가 틀린 시트는 헤더 오류만 알리고 그 시트의 셀 값과 키 중복은 검사하지 않습니다.
- 오류는 아니지만 경고로 알리는 것도 있습니다. 값의 앞뒤 공백과 숫자 셀의 백분율, 통화, 천 단위 구분 서식입니다. 앞뒤 공백은 [문자열 셀](../guide-data/01-sheet.md#문자열-셀) 에서, 숫자 셀의 서식은 [수식과 서식](../guide-data/01-sheet.md#수식과-서식) 에서 설명합니다.
- 추출기는 시트를 하나씩 읽습니다. 다른 시트의 값과 맞춰 보는 외래 키 검사와 코드로 적은 `Validate` 는 추출할 때 실행되지 않습니다.

오류를 읽는 법과 자주 보는 오류는 [추출해서 데이터 확인](../guide-data/02-extract.md#오류-읽는-법) 에서 설명합니다.

## 로드

`LoadAsync` 는 다음을 검사하고 모두 통과한 뒤에 `Current` 를 교체합니다.

|검사|추출|
|-|-|
|테이블마다 CSV 를 읽으며 헤더, 셀 값의 타입, Attribute 로 선언한 조건, `[Key]` 의 중복을 검사합니다|같은 검사를 합니다|
|테이블의 `Validate` 를 호출합니다|하지 않습니다|
|`[ForeignKey]` 와 `[SwitchForeignKey]` 를 붙인 컬럼의 값이 가리키는 테이블에 있는지 검사합니다|하지 않습니다|
|`StaticDataManager` 를 상속한 타입의 `Validate` 를 호출합니다|하지 않습니다|
|ViewSet 을 선언했다면 뷰를 생성하고 뷰마다 `Validate` 를 호출합니다|하지 않습니다|

- 셀 값과 Attribute 의 조건은 추출과 로드에서 둘 다 검사합니다. 추출한 뒤에 CSV 가 바뀌었더라도 잘못된 값은 로드에서 걸립니다.
- 추출에서 하지 않는 검사는 로드할 때만 실행됩니다. 배포 전에 실행하려면 추출한 CSV 를 한 번 로드해 보는 테스트를 둡니다. [3. 로드 검사](../guide-code/05-build-pipeline.md#3-로드-검사) 에서 설명합니다.

## 검증을 직접 추가하는 자리

|자리|쓰는 때|실행되는 시점|
|-|-|-|
|파라미터의 Attribute|컬럼 하나, 또는 한 행 안의 두 컬럼으로 검사할 수 있는 규칙|추출, 로드|
|테이블의 `Validate()`|한 테이블의 여러 행을 함께 봐야 하는 규칙|로드. 그 테이블이 만들어진 바로 뒤|
|`StaticDataManager` 를 상속한 타입의 `Validate(TableSet)`|여러 테이블을 함께 봐야 하는 규칙|로드. 외래 키 검사가 끝난 뒤|
|뷰의 `Validate()`|뷰가 만든 자료를 확인하는 규칙|로드. 그 뷰가 생성된 바로 뒤|

`Validate` 는 재정의해서 쓰고 규칙에 어긋나면 예외를 던집니다.

```csharp
public partial class ItemTable : StaticDataTable<ItemRecord>
{
    protected override void Validate()
    {
        foreach (var category in Enum.GetValues<ItemCategory>())
        {
            if (!Records.Any(x => x.Category == category))
            {
                throw new InvalidOperationException($"'{category}' 분류의 아이템이 없습니다.");
            }
        }
    }
}
```

- 컬럼 하나로 검사할 수 있는 규칙은 Attribute 로 선언합니다. Attribute 는 추출할 때도 검사하므로 데이터 작업자가 미리 확인할 수 있습니다.
- 다른 테이블의 값을 가리키는 컬럼은 `Validate` 가 아니라 `[ForeignKey]` 로 검사합니다.
- `StaticDataManager` 를 상속한 타입의 `Validate` 는 외래 키 검사를 통과한 TableSet 을 받습니다. `[ForeignKey]` 를 붙인 컬럼의 값으로 다른 테이블의 레코드를 찾아도 됩니다.
- 예외의 문구는 직접 적습니다. 고칠 데이터를 찾을 수 있도록 어느 값이 왜 틀렸는지를 적습니다.

자리마다 예제는 다음 문서에 있습니다.

- [테이블에서 하는 추가 검증](../guide-code/01-record-and-table.md#테이블에서-하는-추가-검증)
- [여러 테이블을 함께 보는 검증](../guide-code/03-load.md#여러-테이블을-함께-보는-검증)
- [뷰에서 하는 검증](../guide-code/04-views.md#뷰에서-하는-검증)

## 오류가 모여 나오는 방식

### 프로젝트 빌드

선언에 결함이 있으면 빌드가 `SDP` 로 시작하는 오류로 멈춥니다. 오류에는 `SDP0004` 같은 번호와 고칠 레코드, 파라미터의 이름이 나옵니다.

### CSV 추출

추출기는 오류를 `[Error]` 로 시작하는 줄로 출력합니다. 오류는 고칠 Excel 파일과 시트의 이름으로 시작하고 셀 값이 문제이면 셀 주소와 헤더 이름을 함께 알려 줍니다. 마지막 줄은 오류가 난 레코드의 수입니다.

### 로드

`LoadAsync` 가 예외를 던집니다. 실패한 곳에 따라 예외가 다릅니다.

|실패한 곳|예외|`Message` 가 시작하는 말|`InnerExceptions`|
|-|-|-|-|
|테이블 로드, 테이블의 `Validate`|`AggregateException`|`하나 이상의 테이블 로드에 실패했습니다.`|실패한 테이블마다 하나|
|외래 키 검사|`AggregateException`|`외래 키 검증에 실패했습니다.`|가리키는 테이블에 없는 값마다 하나|
|`StaticDataManager` 를 상속한 타입의 `Validate`|`Validate` 에서 던진 예외 그대로|직접 적은 문구||
|뷰의 생성자, 뷰의 `Validate`|`AggregateException`|`하나 이상의 뷰 생성에 실패했습니다.`|실패한 뷰마다 하나. 뷰가 던진 원래 예외는 그 예외의 `InnerException` 입니다|

- 한 테이블이 실패해도 나머지 테이블을 끝까지 로드합니다. 뷰도 마찬가지입니다. 그래서 실패한 테이블이나 뷰가 여럿이면 한 번에 모두 볼 수 있습니다.
- 한 테이블에서는 처음 만난 오류 하나만 알립니다.
- 앞 단계가 실패하면 뒤 단계는 실행하지 않습니다. 테이블 로드가 실패하면 외래 키 검사를 하지 않습니다.
- CSV 파일이 없는 테이블의 오류는 `FileNotFoundException` 입니다.
- 오류는 CSV 파일이 아니라 고칠 곳인 Excel 파일과 시트를 가리킵니다.
- Sdp 는 실패한 로드의 오류를 생성자에 넘긴 `ILogger` 에 `Error` 로그 한 건으로 남깁니다. 오류의 내용이 이미 로그에 있으므로 `catch` 에서 다시 로그에 남기지 않습니다. 모양은 [로그](../guide-code/03-load.md#로그) 에서 설명합니다.
- 오류 문구는 실행 환경의 표시 언어를 따릅니다.

```csharp
try
{
    await staticData.LoadAsync("./csv");
}
catch (AggregateException error)
{
    var messages = error.InnerExceptions
        .Select(inner => inner.Message)
        .ToList();
}
```

`messages` 는 화면이나 에디터 창에 보여 줄 문구입니다. 오류 문구의 예는 [실패했을 때](../guide-code/03-load.md#실패했을-때), [검사하는 때와 실패했을 때](../guide-code/02-foreign-keys.md#검사하는-때와-실패했을-때), 뷰의 [실패했을 때](../guide-code/04-views.md#실패했을-때) 에 있습니다.

## 함께 읽을 것

- 컬럼의 조건을 선언하는 Attribute 는 [목차의 찾아보기](../README.md#5-찾아보기) 에서 하나씩 설명합니다.
- 추출기의 옵션과 종료 코드는 [`ExcelColumnExtractor`](./tools/ExcelColumnExtractor.md) 에서 설명합니다.
- `LoadAsync` 의 단계는 [로드 및 조회](../guide-code/03-load.md#로드-순서) 에서 설명합니다.
- 프로젝트를 빌드할 때 나는 `SDP` 오류는 [진단 코드](./diagnostics.md) 에서 설명합니다.

---

[목차](../README.md)

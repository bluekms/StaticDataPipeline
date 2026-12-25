# `[SwitchForeignKey]`

같은 레코드의 다른 컬럼 값에 따라 가리키는 테이블이 달라지는 외래 키를 선언합니다. 조건마다 한 줄씩 붙입니다. 쓰는 방법과 오류 문구의 예는 [테이블 사이의 참조 검증의 "값에 따라 가리키는 테이블이 다를 때"](../../guide-code/02-foreign-keys.md#값에-따라-가리키는-테이블이-다를-때) 에서 설명합니다.

## 선언

```csharp
[SwitchForeignKey(string conditionColumnName, string conditionValue, string tableSetName, string recordColumnName)]
```

파라미터에 붙입니다. 한 파라미터에 여러 번 붙일 수 있습니다.

|인자|뜻|
|-|-|
|`conditionColumnName`|조건 컬럼. 같은 레코드에 있는 파라미터의 이름|
|`conditionValue`|조건 컬럼이 이 값일 때 이 줄을 적용합니다. 문자열로 적습니다|
|`tableSetName`|그때 가리키는 테이블. TableSet 의 파라미터 이름|
|`recordColumnName`|그 테이블의 레코드에서 가리키는 파라미터의 이름|

## 예제

```csharp
public enum RewardKind
{
    Item,
    Currency,
}

[StaticDataRecord("GameItems", "Rewards")]
public sealed partial record RewardRecord(
    [Key] int Id,
    RewardKind Kind,
    [SwitchForeignKey(nameof(Kind), "Item", "ItemTable", "Id")]
    [SwitchForeignKey(nameof(Kind), "Currency", "CurrencyTable", "Id")]
    int TargetId,
    int Amount);
```

`Kind` 가 `Item` 인 행의 `TargetId` 는 `ItemTable` 의 `Id` 에, `Currency` 인 행은 `CurrencyTable` 의 `Id` 에 있어야 합니다.

## 조건 값을 적는 형식

조건 값은 조건 컬럼의 타입에 맞춰 읽습니다. 읽을 수 없는 값을 적으면 프로젝트 빌드가 오류로 멈춥니다.

|조건 컬럼의 타입|적는 값|
|-|-|
|enum|멤버 이름이나 숫자. 멤버 이름은 대소문자까지 같아야 합니다|
|정수|그 타입의 범위 안에 있는 숫자|
|`float`, `double`, `decimal`|숫자|
|`bool`|`"true"` 나 `"false"`|
|`char`|한 글자|
|`string`|조건 컬럼의 값 그대로|
|`Guid`|Guid 로 읽을 수 있는 문자열|
|날짜와 시간|조건 컬럼의 `[DateTimeFormat]`, `[TimeSpanFormat]` 과 같은 형식으로 적은 값|

## 규칙

- 조건 컬럼은 기본 타입이나 enum 의 단일 값 컬럼이어야 합니다. 컬렉션, 중첩 레코드, 강타입 래퍼는 조건 컬럼으로 쓸 수 없습니다.
- 한 파라미터에 붙인 `[SwitchForeignKey]` 는 모두 같은 조건 컬럼을 써야 합니다.
- 같은 조건 값을 두 번 적을 수 없습니다. enum 의 멤버 이름과 그 멤버의 숫자처럼 적은 글자가 달라도 같은 값이면 중복입니다.
- 한 파라미터에 `[ForeignKey]` 와 `[SwitchForeignKey]` 를 함께 붙일 수 없습니다.
- 가리키는 테이블과 컬럼의 조건은 `[ForeignKey]` 와 같습니다. 테이블이 같은 TableSet 에 있어야 하고 가리키는 컬럼은 단일 값이어야 하며 두 컬럼의 타입이 맞아야 합니다. 줄마다 가리키는 키의 타입은 달라도 됩니다.
- `[ForeignKey]` 와 달리 `int` 컬럼이 값이 없을 수 있는 컬럼(`int?`)도 가리킬 수 있습니다. 가리키는 컬럼의 값이 비어 있는 행은 찾는 대상에서 빠집니다.
- 강타입 래퍼 안쪽의 파라미터와 `[Ignore]` 를 붙인 파라미터에는 붙일 수 없습니다.
- 선언이 맞는지는 프로젝트를 빌드할 때 검사하고 시트의 값은 `LoadAsync` 로 로드할 때 검사합니다. 추출기는 이 검사를 하지 않습니다.
- 로드할 때 값이 가리키는 테이블에 없는 행과 조건 컬럼의 값이 어느 줄과도 맞지 않는 행이 있으면 로드가 실패합니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0204`|한 파라미터에 `[ForeignKey]` 와 `[SwitchForeignKey]` 를 함께 붙였을 때|
|`SDP0205`|`tableSetName` 에 적은 파라미터가 TableSet 에 없을 때|
|`SDP0206`|`recordColumnName` 에 적은 컬럼이 가리키는 레코드에 없을 때|
|`SDP0207`|가리키는 컬럼에 `[SingleColumnCollection]` 이 붙어 있을 때|
|`SDP0208`|같은 조건 컬럼과 조건 값을 두 번 적었을 때|
|`SDP0209`|조건 컬럼이 같은 레코드의 파라미터가 아닐 때|
|`SDP0210`|한 파라미터에 붙인 `[SwitchForeignKey]` 의 조건 컬럼이 서로 다를 때|
|`SDP0211`|외래 키의 타입과 가리키는 컬럼의 타입이 맞지 않을 때|
|`SDP0212`|조건 컬럼이 enum 인데 조건 값이 멤버 이름도 숫자 값도 아닐 때|
|`SDP0214`|가리키는 컬럼이 컬렉션일 때|
|`SDP0220`|조건 컬럼이 정수인데 조건 값을 그 타입의 값으로 읽을 수 없을 때|
|`SDP0221`|조건 컬럼이 `bool` 인데 조건 값을 `bool` 로 읽을 수 없을 때|
|`SDP0222`|조건 컬럼이 `char` 인데 조건 값이 한 글자가 아닐 때|
|`SDP0223`|조건 컬럼이 `Guid` 인데 조건 값을 `Guid` 로 읽을 수 없을 때|
|`SDP0224`|조건 컬럼이 컬렉션일 때|
|`SDP0225`|적은 글자는 다르지만 같은 값인 조건 값을 두 번 적었을 때|
|`SDP0227`|조건 컬럼이 중첩 레코드나 강타입 래퍼일 때|
|`SDP0228`|조건 컬럼이 실수, 날짜, 시간 타입인데 조건 값을 그 타입의 값으로 읽을 수 없을 때|
|`SDP0229`|강타입 래퍼 안쪽의 파라미터에 붙였을 때|
|`SDP0230`|`[Ignore]` 를 붙인 파라미터에 붙였을 때|
|`SDP0233`|숫자 컬럼이나 `string` 컬럼으로 가리킨 enum 컬럼에 값이 없는 멤버가 있을 때|

## 함께 읽을 것

- [테이블 사이의 참조 검증](../../guide-code/02-foreign-keys.md): 검사하는 때, 오류 문구, 키가 enum 인 테이블을 가리키는 방법.
- [`[ForeignKey]`](./ForeignKey.md)
- [진단 코드](../diagnostics.md)

---

[목차](../../README.md)

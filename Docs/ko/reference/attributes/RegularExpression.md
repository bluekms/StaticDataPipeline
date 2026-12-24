# `[RegularExpression]`

문자열 컬럼의 값이 정규식에 맞는지 검사합니다.

## 선언

```csharp
[RegularExpression(string pattern)]
```

파라미터에 붙입니다.

|인자|뜻|
|-|-|
|`pattern`|.NET 정규식|

## 예제

```csharp
[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    [Key] int Id,
    [RegularExpression(@"^.{1,50}$")] string Title,
    [ForeignKey("ItemTable", "Id")] int RewardItemId);
```

`Title` 은 1 ~ 50자여야 합니다.

## 규칙

- `string` 과 `string?` 파라미터, 원소가 `string` 인 컬렉션에 붙일 수 있습니다. 그 밖의 타입에 붙이면 프로젝트 빌드가 오류로 멈춥니다.
- 값의 일부만 정규식에 맞아도 통과합니다. 값 전체가 맞아야 한다면 정규식을 `^` 로 시작하고 `$` 로 끝냅니다.
- 컬렉션에 붙이면 원소마다 검사합니다.
- nullable 파라미터에서 값이 없는 셀은 검사하지 않습니다.
- 패턴이 올바른 정규식인지는 프로젝트 빌드에서 검사하지 않습니다. 틀린 패턴은 추출과 로드에서 오류가 납니다.
- CSV 를 추출할 때와 데이터를 로드할 때 검사합니다. 정규식에 맞지 않는 값이 있으면 추출과 로드가 실패합니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0016`|`string` 이 아닌 타입의 파라미터나 원소가 `string` 이 아닌 컬렉션에 붙였을 때|

## 함께 읽을 것

- [레코드와 테이블 추가의 "컬럼에 조건 붙이기"](../../guide-code/01-record-and-table.md#컬럼에-조건-붙이기)
- [`[Range]`](./Range.md)
- [유효성 검사](../validation.md), [진단 코드](../diagnostics.md)

---

[목차](../../README.md)

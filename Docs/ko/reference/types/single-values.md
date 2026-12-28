# 단일 값

셀 하나에서 읽는 값의 타입입니다. 레코드의 파라미터 하나가 시트의 컬럼 하나가 됩니다. 이 문서의 타입은 [컬렉션](./collections.md) 의 원소와 [강타입 래퍼](./strongly-typed-wrappers.md) 가 감싸는 값으로도 씁니다.

## 지원하는 타입

|C# 타입|셀에 적는 값|필요한 Attribute|
|-|-|-|
|`bool`|`true` 나 `false`. 대소문자를 구분하지 않습니다||
|`byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`|정수. `100`, `-5`. 소수점과 천 단위 쉼표는 쓸 수 없습니다||
|`float`, `double`|실수. `0.5`, `-12.25`, `1e-3`||
|`decimal`|실수. `0.5`, `-12.25`. 지수로 적은 값(`1e-3`)은 읽지 않습니다||
|`char`|글자 하나||
|`string`|적은 그대로 읽습니다. 빈 셀은 빈 문자열입니다||
|`Guid`|`xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx` 형태의 값||
|enum|멤버 이름. 대소문자를 구분합니다||
|`DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`|`[DateTimeFormat]` 에 적은 형식 그대로|[`[DateTimeFormat]`](../attributes/DateTimeFormat.md)|
|`TimeSpan`|`[TimeSpanFormat]` 에 적은 형식 그대로|[`[TimeSpanFormat]`](../attributes/TimeSpanFormat.md)|

- 셀 하나에서 읽는 타입은 이 표가 전부입니다. `List<int>` 나 `object` 처럼 Sdp 가 읽지 못하는 타입을 파라미터로 선언하면 프로젝트 빌드가 오류로 멈춥니다.
- 숫자는 PC 의 지역 설정과 상관없이 소수점을 `.` 으로 읽습니다.
- 날짜와 시간 타입은 형식을 꼭 선언합니다. `[DateTimeFormat]` 이나 `[TimeSpanFormat]` 이 없으면 프로젝트 빌드가 오류로 멈춥니다.
- `string` 이 아닌 타입은 셀을 비워 둘 수 없습니다. 값이 없을 수 있는 컬럼은 [nullable 로 선언](#값이-없을-수-있는-컬럼) 합니다.
- `[Key]` 를 붙인 enum 컬럼과 그 enum 타입의 외래 키 컬럼은 숫자도 받습니다. [강타입 래퍼와 enum 키](./strongly-typed-wrappers.md#enum-키) 에서 설명합니다.

## 예제

```csharp
public enum ItemCategory
{
    Consumable,
    Weapon,
    Armor,
}

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    int Price,
    ItemCategory Category,
    bool IsTradable,
    [DateTimeFormat("yyyy-MM-dd")] DateTime ReleaseDate,
    [NullString("-")] int? MaxStack);
```

|       | **A** | **B**  | **C** | **D**      | **E**      | **F**       | **G**    |
|-------|-------|--------|-------|------------|------------|-------------|----------|
| **1** | Id    | Name   | Price | Category   | IsTradable | ReleaseDate | MaxStack |
| **2** | 1     | Potion | 100   | Consumable | true       | 2026-03-01  | 99       |
| **3** | 2     | Sword  | 5000  | Weapon     | false      | 2026-03-15  | -        |

## 값의 조건을 정하는 Attribute

|Attribute|붙일 수 있는 타입|
|-|-|
|[`[Range]`](../attributes/Range.md)|숫자, `string`, `char`, enum, 날짜와 시간 타입|
|[`[RegularExpression]`](../attributes/RegularExpression.md)|`string`|
|[`[DateTimeFormat]`](../attributes/DateTimeFormat.md)|`DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`|
|[`[TimeSpanFormat]`](../attributes/TimeSpanFormat.md)|`TimeSpan`|
|[두 컬럼을 비교하는 Attribute](../attributes/comparison.md)|해당 문서에서 설명합니다|

타입에 맞지 않는 Attribute 를 붙이면 프로젝트 빌드가 오류로 멈춥니다.

## 값이 없을 수 있는 컬럼

값이 없을 수 있는 컬럼은 타입에 `?` 를 붙이고 [`[NullString]`](../attributes/NullString.md) 으로 값이 없다는 표시를 정합니다. 위 표의 모든 타입에 쓸 수 있습니다.

```csharp
[NullString("-")] int? MaxStack,
[NullString("")] ItemCategory? SubCategory,
[NullString("없음")] string? Description
```

- 셀의 값이 표시와 똑같으면 `null` 로 읽습니다. 띄어쓰기와 대소문자까지 같아야 합니다. 다르면 그 타입의 값으로 읽습니다.
- `[NullString("")]` 은 빈 셀을 표시로 정한 것입니다.
- `string?` 컬럼도 표시와 같은 셀만 `null` 입니다. 표시가 `-` 인 `string?` 컬럼의 빈 셀은 빈 문자열입니다.
- nullable 파라미터에는 `[NullString]` 을 꼭 붙입니다. nullable 이 아닌 파라미터에는 붙일 수 없습니다.
- `[Key]` 를 붙인 파라미터는 nullable 일 수 없습니다.

## 유니티에서 쓸 수 없는 타입

`DateOnly` 와 `TimeOnly` 는 .NET Standard 2.1 에 없어 유니티에서 쓸 수 없습니다. 유니티와 함께 쓰는 레코드는 `DateTime` 으로 선언합니다. [유니티에서 사용](../../guide-code/06-unity.md#3-c-9-에-맞춰-선언하기) 에서 설명합니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0004`|지원하지 않는 타입의 파라미터를 선언했을 때. 날짜와 시간 타입에 형식 Attribute 가 없을 때. nullable 파라미터에 `[NullString]` 이 없을 때|
|`SDP0016`|파라미터의 타입에 붙일 수 없는 Attribute 를 붙였을 때. nullable 이 아닌 파라미터에 `[NullString]` 을 붙인 경우도 여기에 듭니다|
|`SDP0020`|`[NullString]` 에 `null` 을 넘겼을 때|
|`SDP0022`|`[Key]` 를 붙인 파라미터를 nullable 로 선언했을 때|

## 함께 읽을 것

- 컬럼에 조건을 붙이는 방법은 [레코드와 테이블 추가](../../guide-code/01-record-and-table.md#컬럼에-조건-붙이기) 에서 설명합니다.
- 데이터 작업자가 값이 없는 셀, enum, 날짜와 시각을 적는 방법은 [시트 작성](../../guide-data/01-sheet.md) 에서 설명합니다.
- 강타입 래퍼와 enum 키는 [강타입 래퍼와 enum 키](./strongly-typed-wrappers.md) 에서 설명합니다.
- 각 진단의 뜻과 고치는 방법은 [진단 코드](../diagnostics.md) 에서 설명합니다.

---

[목차](../../README.md)

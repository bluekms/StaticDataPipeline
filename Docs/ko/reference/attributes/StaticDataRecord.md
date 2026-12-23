# `[StaticDataRecord]`

레코드가 어느 Excel 파일의 어느 시트를 읽는지 정합니다. 추출기는 이 Attribute 를 붙인 레코드를 찾아 그 시트를 CSV 로 추출합니다.

## 선언

```csharp
[StaticDataRecord(string excelFileName, string sheetName, string? startCell = null)]
```

레코드에 붙입니다.

|인자|뜻|
|-|-|
|`excelFileName`|확장자를 뺀 Excel 파일 이름|
|`sheetName`|시트 이름|
|`startCell`|헤더가 시작하는 셀. 적지 않으면 추출기의 `--start-cell` 을 따르고 그것도 없으면 `A1` 입니다|

## 예제

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    int Price);

[StaticDataRecord("GameItems", "Heroes", "B3")]
public sealed partial record HeroRecord(
    [Key] int Id,
    string Name,
    int Level);
```

`ItemRecord` 는 `GameItems.xlsx` 의 `Items` 시트를 읽고 추출한 CSV 의 이름은 `GameItems.Items.csv` 입니다. `HeroRecord` 는 `Heroes` 시트의 헤더를 셀 B3 부터 읽습니다.

## 규칙

- 레코드는 `sealed partial record` 로 선언하고 괄호 안에 파라미터를 적는 형태(primary 생성자)로 선언합니다.
- 제네릭 레코드와 제네릭 타입 안에 선언한 레코드에는 붙일 수 없습니다.
- 다른 타입 안에 선언한 레코드라면 감싸는 타입도 모두 `partial` 이어야 합니다.
- 테이블의 레코드에는 꼭 붙입니다. `StaticDataTable<레코드>` 의 레코드에 `[StaticDataRecord]` 가 없으면 프로젝트 빌드가 오류로 멈춥니다.
- 다른 레코드의 파라미터 타입으로만 쓰는 중첩 레코드와 강타입 래퍼에는 붙이지 않아도 됩니다.
- Excel 파일 이름과 시트 이름은 대소문자까지 같아야 합니다.
- `startCell` 을 적은 레코드는 `--start-cell` 과 상관없이 그 셀에서 읽습니다. 두 값이 다르면 추출기가 경고를 남기고 `startCell` 을 따릅니다.
- `startCell` 에 빈 문자열이나 공백만 적으면 추출이 실패합니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0001`|레코드를 `partial` 로 선언하지 않았을 때|
|`SDP0002`|레코드를 감싸는 타입이 `partial` 이 아닐 때|
|`SDP0006`|레코드에 primary 생성자가 없을 때|
|`SDP0012`|레코드가 제네릭이거나 제네릭 타입 안에 있을 때|
|`SDP0035`|레코드를 `sealed` 로 선언하지 않았을 때|
|`SDP0215`|테이블의 레코드에 `[StaticDataRecord]` 가 없을 때|

## 함께 읽을 것

- [레코드와 테이블 추가의 "레코드 선언"](../../guide-code/01-record-and-table.md#레코드-선언)
- [시트 작성의 "헤더가 시작하는 셀"](../../guide-data/01-sheet.md#헤더가-시작하는-셀)
- [`StaticDataTable`](../classes/StaticDataTable.md), [`ExcelColumnExtractor`](../tools/ExcelColumnExtractor.md)
- [진단 코드](../diagnostics.md)

---

[목차](../../README.md)

# `[ColumnName]`

시트의 헤더 이름이 레코드의 파라미터 이름과 다를 때 그 컬럼의 헤더 이름을 적는 Attribute 입니다. 일반적으로 두 이름을 같게 만들지만 한쪽에서 바꾼 이름이 아직 다른 쪽에 반영되지 않았거나, 코드에서 부르는 이름과 시트에서 부르는 이름이 서로 다를 때 사용합니다.

## 선언

```csharp
[ColumnName(string name)]
```

레코드의 파라미터에 붙입니다.

|인자|뜻|
|-|-|
|`name`|시트의 헤더에 적는 이름. 대소문자까지 같아야 합니다|

## 예제

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    [ColumnName("ItemName")] string Name,
    int Price);
```

|       | **A** | **B**    | **C** |
|-------|-------|----------|-------|
| **1** | Id    | ItemName | Price |
| **2** | 1     | Potion   | 100   |

프로그램에서는 `item.Name` 으로 읽고 시트와 CSV 의 헤더는 `ItemName` 입니다.

## 규칙

- 붙이지 않은 파라미터는 파라미터 이름이 헤더 이름입니다.
- 이름에 `,`, `"`, `.`, `[`, `]`, 줄바꿈을 넣을 수 없습니다. 넣으면 추출기와 표준 헤더 생성기가 오류를 냅니다. 프로젝트 빌드에서는 검사하지 않습니다.
- 컬렉션이나 중첩 레코드의 파라미터에 붙이면 표준 헤더에서 그 자리의 이름이 바뀝니다. `[ColumnName("Scores")][Length(3)] ImmutableArray<int> ScoreList` 의 헤더는 `Scores[0]`, `Scores[1]`, `Scores[2]` 입니다.
- 표준 헤더 생성기도 `[ColumnName]` 에 적은 이름으로 헤더를 만듭니다.
- `[ForeignKey]` 의 둘째 인자와 `[Interval]` 의 인자에는 `[ColumnName]` 에 적은 이름이 아니라 파라미터 이름을 적습니다.

## 함께 읽을 것

- [레코드와 테이블 추가의 컬럼에 조건 붙이기](../../guide-code/01-record-and-table.md#컬럼에-조건-붙이기)
- [표준 헤더 생성과 사용의 표준 헤더](../../guide-common/standard-header.md#표준-헤더)
- [`[StaticDataRecord]`](./StaticDataRecord.md)

---

[목차](../../README.md)

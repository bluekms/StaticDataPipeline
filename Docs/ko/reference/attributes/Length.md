# `[Length]`

컬렉션에 담을 수 있는 원소의 개수를 정하는 Attribute 입니다. 정확한 개수나 최소와 최대의 범위로 적습니다.

## 선언

```csharp
[Length(int length)]
[Length(int minimumLength, int maximumLength)]
```

레코드의 컬렉션 파라미터에 붙입니다.

|인자|뜻|
|-|-|
|`length`|원소의 개수. 정확히 이 개수여야 합니다|
|`minimumLength`|원소의 최소 개수|
|`maximumLength`|원소의 최대 개수|

## 예제

```csharp
[StaticDataRecord("StudentReport", "Grades")]
public sealed partial record StudentRecord(
    [Key] int Id,
    string Name,
    [Length(2, 3)] ImmutableArray<SubjectScore> Subjects);

public sealed partial record SubjectScore(string Subject, int Score);
```

|       | **A** | **B** | **C**               | **D**             | **E**               | **F**             | **G**               | **H**             |
|-------|-------|-------|---------------------|-------------------|---------------------|-------------------|---------------------|-------------------|
| **1** | Id    | Name  | Subjects[0].Subject | Subjects[0].Score | Subjects[1].Subject | Subjects[1].Score | Subjects[2].Subject | Subjects[2].Score |
| **2** | 1     | Alice | Math                | 90                | English             | 85                | Science             | 88                |

## 규칙

여러 셀에 나누어 적는 컬렉션은 선언에 따라 시트에 둘 수 있는 헤더의 수가 정해집니다.

|선언|표준 헤더 생성기가 만드는 헤더|시트에 둘 수 있는 묶음|
|-|-|-|
|`[Length(3)]`|`[0]` 부터 `[2]` 까지 셋|정확히 셋|
|`[Length(1, 3)]`|최대 개수인 셋|하나에서 셋. 쓰지 않는 묶음의 헤더는 지웁니다|
|`[Length]` 없음|첫 묶음인 `[0]` 하나|하나 이상. `[1]`, `[2]` 를 필요한 만큼 이어서 적습니다|

- 컬렉션이 아닌 파라미터에는 붙일 수 없습니다.
- 헤더의 번호는 0 부터 빠짐없이 이어져야 합니다.
- `[0]` 은 꼭 있어야 합니다. 컬럼이 없어도 되는 컬렉션은 `[Length(0, 3)]` 처럼 최소를 0 으로 선언합니다.
- 선언한 개수를 넘는 묶음이 시트에 있으면 추출과 로드가 실패합니다.
- 한 셀에 이어 적는 컬렉션(`[SingleColumnCollection]`)에도 붙일 수 있습니다. 그때는 헤더가 바뀌지 않고 셀에 적은 값의 개수를 검사합니다.
- 개수(범위라면 최대 개수)는 1 이상이어야 하고 최소 개수는 0 이상이어야 합니다.
- 최소 개수가 최대 개수보다 클 수 없습니다.
- `[Length(3, 3)]` 처럼 최소와 최대가 같은 선언은 오류입니다. `[Length(3)]` 으로 적습니다.
- 인자가 맞는지는 프로젝트를 빌드할 때 검사하고, 개수는 CSV 를 추출할 때와 데이터를 로드할 때 둘 다 검사합니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0014`|개수(범위라면 최대 개수)가 1 보다 작을 때|
|`SDP0015`|최소 개수가 최대 개수보다 클 때|
|`SDP0016`|컬렉션이 아닌 파라미터에 붙였을 때|
|`SDP0019`|최소 개수가 0 보다 작을 때|
|`SDP0034`|범위로 적은 최소와 최대가 같을 때|

## 함께 읽을 것

- [표준 헤더 생성과 사용의 컬렉션의 개수와 헤더](../../guide-common/standard-header.md#컬렉션의-개수와-헤더)
- [시트 작성의 값을 여러 개 담는 컬럼](../../guide-data/01-sheet.md#값을-여러-개-담는-컬럼)
- [추출해서 데이터 확인의 자주 보는 오류](../../guide-data/02-extract.md#자주-보는-오류): 개수를 넘었을 때 추출기가 내는 문구
- [컬렉션](../types/collections.md)
- [`[SingleColumnCollection]`](./SingleColumnCollection.md)
- [진단 코드](../diagnostics.md)

---

[목차](../../README.md)

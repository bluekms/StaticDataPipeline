# 표준 헤더 생성과 사용

스키마가 복잡한 레코드의 헤더를 표준 헤더 생성기로 만들어 시트에 넣는 방법을 설명합니다. 데이터 작업자와 코드 작업자가 함께 보는 문서입니다.

## 표준 헤더

Sdp 는 시트의 컬럼과 레코드의 파라미터를 이름으로 매핑합니다. 이름이 같으면 그 컬럼의 데이터가 그 파라미터에 들어갑니다.

데이터는 시트에 컬럼으로 나누어 적지만 프로그램은 그 컬럼들을 레코드 안의 레코드나 배열 같은 자료구조로 묶어 씁니다. 여러 컬럼이 자료구조의 어느 자리에 들어가는지를 컬럼 이름으로 표현하는 것이 **표준 헤더** 입니다.

자료구조가 단순하면 컬럼 이름과 파라미터 이름을 같게 적는 것으로 충분합니다.

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    int Price);
```

|       | **A** | **B**  | **C** |
|-------|-------|--------|-------|
| **1** | Id    | Name   | Price |
| **2** | 1     | Potion | 100   |

이런 헤더는 손으로 적으면 됩니다.

과목과 점수처럼 여러 컬럼이 한 묶음이고 그 묶음이 되풀이되면 헤더가 길어집니다. 학생 한 명에게 과목과 점수의 묶음이 둘이나 셋 있는 예입니다.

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

표준 헤더를 만드는 규칙은 다음과 같습니다.

|레코드의 선언|표준 헤더|
|-|-|
|단일 값 파라미터|파라미터 이름|
|중첩 레코드|`Parent.Child` 처럼 `.` 으로 이어 붙입니다|
|여러 셀에 나누어 적는 컬렉션|`Name[0]`, `Name[1]` 처럼 번호를 붙입니다. 원소가 레코드이면 `Subjects[0].Subject`, `Subjects[0].Score` 로 이어집니다|
|한 셀에 이어 적는 컬렉션 (`[SingleColumnCollection]`)|파라미터 이름 하나|
|컬럼 이름이 파라미터 이름과 다를 때 (`[ColumnName]`)|`[ColumnName("시트의 컬럼 이름")]` 에 적은 이름|

묶음의 파라미터가 늘거나 묶음 수가 바뀌면 헤더를 처음부터 다시 맞춰야 합니다. 이 일을 **표준 헤더 생성기** `StaticDataHeaderGenerator` 가 대신합니다.

## 헤더 생성

표준 헤더 생성기는 레코드 `.cs` 파일을 읽어 표준 헤더를 Markdown 문서로 만듭니다. 레코드 선언이 완성된 뒤에 실행합니다. 실행 파일은 추출기와 같은 도구 zip 에 들어 있습니다.

레코드 하나의 헤더를 만들 때는 `header` 명령을 씁니다.

```bash
./StaticDataHeaderGenerator.exe header --record-path ./Records --record-name StudentRecord --output-file ./Headers/Student.md
```

|인자|뜻|
|-|-|
|`header`|레코드 하나의 헤더를 만드는 명령|
|`--record-path`|레코드 `.cs` 파일이 있는 폴더|
|`--record-name`|헤더를 만들 레코드의 이름|
|`--output-file`|헤더를 쓸 Markdown 파일. 생략하면 콘솔에만 출력합니다|

`./Headers/Student.md` 가 만들어집니다.

````markdown
# StaticDataHeaderGenerator Results

## StudentRecord
- Excel File: `StudentReport.xlsx`
- Sheet Name: `Grades`

### Headers (List)
- Id
- Name
- Subjects[0].Subject
- Subjects[0].Score
- Subjects[1].Subject
- Subjects[1].Score
- Subjects[2].Subject
- Subjects[2].Score

### Headers (TSV)
```
Id	Name	Subjects[0].Subject	Subjects[0].Score	Subjects[1].Subject	Subjects[1].Score	Subjects[2].Subject	Subjects[2].Score
```
````

- `Headers (List)` 는 헤더를 한 줄에 하나씩 적은 목록입니다. 눈으로 확인할 때 봅니다.
- `Headers (TSV)` 는 헤더를 탭으로 이은 한 줄입니다. 시트에 붙여 넣을 때 씁니다.

`[StaticDataRecord]` 를 붙인 모든 레코드의 헤더를 한 번에 만들 때는 `all-header` 명령을 씁니다. 파일 하나에 레코드마다 절이 하나씩 만들어집니다.

```bash
./StaticDataHeaderGenerator.exe all-header --record-path ./Records --output-file ./Headers/AllHeaders.md
```

|인자|뜻|
|-|-|
|`all-header`|`[StaticDataRecord]` 를 붙인 모든 레코드의 헤더를 만드는 명령|
|`--record-path`|레코드 `.cs` 파일이 있는 폴더|
|`--output-file`|헤더를 쓸 Markdown 파일|

스키마가 바뀌어 레코드를 고쳤다면 헤더를 다시 생성합니다. 생성한 파일을 늘 같은 자리에 두면 누구나 그 파일에서 최신 헤더를 찾을 수 있습니다.

## 시트에 붙여 넣기

1. 만들어진 Markdown 파일을 열고 해당 레코드의 `Headers (TSV)` 아래 한 줄을 복사합니다. 위아래의 ` ``` ` 줄은 복사하지 않습니다.
2. Excel 파일의 해당 시트에서 헤더가 시작하는 셀 하나를 선택합니다.
3. 붙여 넣습니다. 탭마다 다음 셀로 넘어가 헤더 한 행이 채워집니다.

붙여 넣은 뒤에는 헤더와 그 아래 데이터가 맞는지 확인합니다. 생성기는 레코드의 선언 순서대로 헤더를 만들고 시트의 데이터는 알지 못합니다. 다음 경우에는 한 줄을 통째로 붙여 넣으면 헤더와 데이터가 어긋납니다.

- 시트의 컬럼 순서가 레코드의 파라미터 순서와 다른 경우
- 메모처럼 레코드에 없는 컬럼이 사이에 있는 경우

이럴 때는 `Headers (List)` 를 보면서 컬럼마다 맞는 헤더를 적거나, 붙여 넣은 뒤 데이터 컬럼의 순서를 헤더에 맞춥니다. 추출기는 헤더 이름으로 컬럼을 찾으므로 컬럼 순서는 어느 쪽이어도 됩니다.

표준 헤더에 있는 컬럼은 시트에 모두 있어야 합니다. 하나라도 빠지면 추출이 실패하고 추출기가 어느 헤더가 없는지 알려 줍니다. 데이터가 아직 준비되지 않은 컬럼이 있다면 데이터 작업자와 먼저 맞춥니다.

## 헤더가 정해지기 전에 데이터 채우기

레코드 선언이 완성되지 않았어도 데이터는 먼저 채울 수 있습니다. 헤더 행 위에 알아보기 쉬운 임시 이름을 적는 행을 하나 두는 방법입니다.

표준 헤더가 시작하는 셀을 B3 으로 정했다면 시트를 이렇게 구성합니다.

|       | **A** | **B**  | **C** | **D**     | **E**     | **F**     | **G**     |
|-------|-------|--------|-------|-----------|-----------|-----------|-----------|
| **1** |       | 성적표 |       |           |           |           |           |
| **2** |       | 번호   | 이름  | 수학 과목 | 수학 점수 | 영어 과목 | 영어 점수 |
| **3** |       |        |       |           |           |           |           |
| **4** |       | 1      | Alice | Math      | 90        | English   | 85        |
| **5** |       | 2      | Bob   | Math      | 70        | English   | 95        |

- 2행은 사람이 읽는 임시 이름입니다. 추출기는 헤더 행보다 위에 있는 행을 읽지 않습니다.
- 3행은 표준 헤더를 넣을 자리입니다. 레코드가 완성되면 생성한 헤더를 셀 B3 에 붙여 넣습니다.
- 생성기는 최대 개수인 세 묶음의 헤더를 만듭니다. 이 시트처럼 과목이 둘이면 붙여 넣은 뒤 `Subjects[2].Subject`, `Subjects[2].Score` 헤더를 지웁니다.
- 4행부터 데이터를 채웁니다.
- 추출기에는 표준 헤더가 시작하는 셀을 알려 줍니다. 이 시트는 `--start-cell B3` 입니다. 임시 이름을 적은 2행은 헤더가 아닙니다.

표준 헤더를 붙여 넣은 뒤에도 2행은 그대로 두어도 됩니다. 긴 표준 헤더 대신 2행을 보고 컬럼을 알아볼 수 있습니다.

## 컬렉션의 개수와 헤더

여러 셀에 나누어 적는 컬렉션은 `[Length]` 를 어떻게 적었느냐에 따라 생성기가 만드는 헤더의 묶음 수가 달라집니다.

|선언|생성기가 만드는 헤더|시트에 둘 수 있는 묶음|
|-|-|-|
|`[Length(3)]`|`[0]` 부터 `[2]` 까지 셋|정확히 셋|
|`[Length(1, 3)]`|최대 개수인 셋|하나에서 셋. 쓰지 않는 묶음의 헤더는 지웁니다|
|`[Length]` 없음|첫 묶음인 `[0]` 하나|하나 이상. `[1]`, `[2]` 를 필요한 만큼 이어서 적습니다|

- 번호는 0 부터 빠짐없이 이어져야 합니다.
- `[0]` 은 꼭 있어야 합니다. 컬럼이 없어도 되는 컬렉션은 `[Length(0, 3)]` 처럼 최소를 0 으로 선언합니다.
- 선언한 개수를 넘는 묶음이 시트에 있으면 추출이 실패합니다.
- `[Length(3, 3)]` 처럼 최소와 최대가 같은 선언은 오류입니다. `[Length(3)]` 으로 적습니다.
- `[Length]` 는 한 셀에 이어 적는 컬렉션에도 붙일 수 있습니다. 그때는 헤더가 바뀌지 않고 추출기가 셀에 적은 값의 개수를 검사합니다.

## 스키마가 바뀌었을 때

스키마가 바뀌면 레코드와 시트의 헤더를 함께 고칩니다. 묶음의 구성이나 개수처럼 자료구조가 달라졌다면 표준 헤더를 다시 생성해 시트의 헤더 행에 반영합니다.

시트의 헤더와 레코드가 맞지 않으면 추출기가 알려 줍니다. 어느 헤더가 없는지와 함께 시트의 헤더와 레코드의 헤더를 나란히 보여 줍니다. 아래 예의 굵은 글자는 서로 다른 곳을 이 문서에서 표시한 것입니다.

<pre>
[Error] 'StudentReport' Excel 파일의 'Grades' 시트 (레코드 StudentRecord): 시트에 'Subjects[0].Subject' 헤더가 없습니다.
헤더 행의 시작 셀: A1
시트 헤더: { Id, Name, <b>수학과목</b>, Subjects[0].Score, Subjects[1].Subject, Subjects[1].Score, Subjects[2].Subject, Subjects[2].Score }
레코드 헤더: { Id, Name, <b>Subjects[0].Subject</b>, Subjects[0].Score, Subjects[1].Subject, Subjects[1].Score, Subjects[2].Subject, Subjects[2].Score }
</pre>

## 다음에 읽을 것

- 표준 헤더 생성기의 모든 옵션은 [`StaticDataHeaderGenerator`](../reference/tools/StaticDataHeaderGenerator.md) 에서 설명합니다.
- 컬렉션과 중첩 레코드를 선언하는 방법은 [컬렉션](../reference/types/collections.md) 과 [중첩 레코드](../reference/types/nested-records.md) 에서 설명합니다.
- 시트를 고친 뒤 확인하는 방법은 [추출해서 데이터 확인](../guide-data/02-extract.md) 에서 설명합니다.

---

[목차](../README.md)

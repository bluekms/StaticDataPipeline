# 표준 헤더 생성과 사용

스키마가 복잡한 레코드의 헤더를 표준 헤더 생성기로 만들어 시트에 넣는 방법을 설명합니다. 데이터 작업자와 코드 작업자가 함께 보는 문서입니다.

## 표준 헤더

시트의 헤더 이름은 레코드 선언에서 정해집니다. 이 이름을 **표준 헤더** 라고 부릅니다. 추출기는 시트에서 표준 헤더와 같은 이름의 컬럼을 찾아 읽습니다.

스키마가 단순한 레코드는 파라미터 이름이 곧 표준 헤더입니다.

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

레코드 안에 레코드의 배열이 있으면 표준 헤더가 길어집니다. 학생 한 명이 과목과 점수의 묶음 셋을 갖는 레코드입니다.

```csharp
[StaticDataRecord("StudentReport", "Grades")]
public sealed partial record StudentRecord(
    [Key] int Id,
    string Name,
    [Length(3)] ImmutableArray<SubjectScore> Subjects);

public sealed record SubjectScore(string Subject, int Score);
```

|       | **A** | **B** | **C**               | **D**             | **E**               | **F**             | **G**               | **H**             |
|-------|-------|-------|---------------------|-------------------|---------------------|-------------------|---------------------|-------------------|
| **1** | Id    | Name  | Subjects[0].Subject | Subjects[0].Score | Subjects[1].Subject | Subjects[1].Score | Subjects[2].Subject | Subjects[2].Score |
| **2** | 1     | Alice | Math                | 90                | English             | 85                | Science             | 88                |

표준 헤더를 만드는 규칙은 다음과 같습니다.

|레코드의 선언|표준 헤더|
|-|-|
|단일 값 파라미터|파라미터 이름. `[ColumnName]` 을 붙였으면 거기에 적은 이름|
|중첩 레코드|`Parent.Child` 처럼 `.` 으로 잇습니다|
|여러 셀에 나누어 적는 컬렉션|`Name[0]`, `Name[1]` 처럼 번호를 붙입니다. 원소가 레코드이면 `Name[0].Child` 로 이어집니다|
|한 셀에 이어 적는 컬렉션 (`[SingleColumnCollection]`)|파라미터 이름 하나|
|`[Ignore]` 를 붙인 파라미터|헤더에 없습니다|

묶음의 파라미터가 늘거나 되풀이 횟수가 바뀌면 헤더를 처음부터 다시 맞춰야 합니다. 이 일을 **표준 헤더 생성기** `StaticDataHeaderGenerator` 가 대신합니다.

## 헤더 생성

표준 헤더 생성기는 레코드 `.cs` 파일을 읽어 표준 헤더를 Markdown 문서로 만듭니다. 레코드 선언이 완성된 뒤에 실행합니다. 실행 파일은 추출기와 같은 도구 zip 에 들어 있습니다.

레코드 하나의 헤더를 만들 때는 `header` 명령을 씁니다.

```bash
./StaticDataHeaderGenerator.exe header --record-path ./Records --record-name StudentRecord --output-file ./Headers/Student.md
```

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

폴더의 모든 레코드를 한 번에 만들 때는 `all-header` 명령을 씁니다. 파일 하나에 레코드마다 절이 하나씩 만들어집니다.

```bash
./StaticDataHeaderGenerator.exe all-header --record-path ./Records --output-file ./Headers/AllHeaders.md
```

레코드가 바뀔 때마다 다시 실행해 같은 자리에 올려 두면 시트를 고치는 사람이 언제나 같은 파일에서 최신 헤더를 찾을 수 있습니다.

## 시트에 붙여 넣기

1. 만들어진 Markdown 파일을 열고 해당 레코드의 `Headers (TSV)` 아래 한 줄을 복사합니다. 위아래의 ` ``` ` 줄은 복사하지 않습니다.
2. Excel 파일의 해당 시트에서 헤더가 시작하는 셀 하나를 선택합니다.
3. 붙여 넣습니다. 탭마다 다음 셀로 넘어가 헤더 한 행이 채워집니다.

붙여 넣은 뒤에는 헤더와 그 아래 데이터가 맞는지 확인합니다. 생성기는 레코드의 선언 순서대로 헤더를 만들고 시트의 데이터는 알지 못합니다. 다음 경우에는 한 줄을 통째로 붙여 넣으면 헤더와 데이터가 어긋납니다.

- 시트의 컬럼 순서가 레코드의 파라미터 순서와 다른 경우
- 메모처럼 레코드에 없는 컬럼이 사이에 있는 경우

이럴 때는 `Headers (List)` 를 보면서 컬럼마다 맞는 헤더를 적거나, 붙여 넣은 뒤 데이터 컬럼의 순서를 헤더에 맞춥니다. 추출기는 헤더 이름으로 컬럼을 찾으므로 컬럼 순서는 어느 쪽이어도 됩니다.

## 헤더가 정해지기 전에 데이터 채우기

레코드 선언이 완성되지 않았어도 데이터는 먼저 채울 수 있습니다. 헤더 행 위에 알아보기 쉬운 임시 이름을 적는 행을 하나 두는 방법입니다.

헤더가 시작하는 셀을 B3 으로 합의했다면 시트를 이렇게 구성합니다.

|       | **A** | **B**  | **C** | **D**     | **E**     | **F**     | **G**     |
|-------|-------|--------|-------|-----------|-----------|-----------|-----------|
| **1** |       | 성적표 |       |           |           |           |           |
| **2** |       | 번호   | 이름  | 수학 과목 | 수학 점수 | 영어 과목 | 영어 점수 |
| **3** |       |        |       |           |           |           |           |
| **4** |       | 1      | Alice | Math      | 90        | English   | 85        |
| **5** |       | 2      | Bob   | Math      | 70        | English   | 95        |

- 2행은 사람이 읽는 임시 이름입니다. 추출기는 헤더 행보다 위에 있는 행을 읽지 않습니다.
- 3행은 표준 헤더를 넣을 자리입니다. 레코드가 완성되면 생성한 헤더를 셀 B3 에 붙여 넣습니다.
- 4행부터 데이터를 채웁니다.

표준 헤더를 붙여 넣은 뒤에도 2행은 그대로 두어도 됩니다. 긴 표준 헤더 대신 2행을 보고 컬럼을 알아볼 수 있습니다.

```mermaid
flowchart LR
    Agree["파일, 시트, 컬럼 합의"] --> Data["임시 이름을 적고 데이터 입력"]
    Agree --> Record["레코드 선언"]
    Record --> Gen["표준 헤더 생성"]
    Gen --> Paste["시트에 붙여 넣기"]
    Data --> Paste
    Paste --> Extract["추출"]
    classDef human fill:#ffe8b3,stroke:#b8860b,color:#000
    classDef sdp fill:#cfe8ff,stroke:#1f6fb2,color:#000
    class Agree,Data,Record,Paste human
    class Gen,Extract sdp
```

노란색은 사람이 하는 일이고 파란색은 도구가 하는 일입니다.

## 개수를 정하지 않은 컬렉션

위의 `Subjects` 는 `[Length(3)]` 으로 묶음이 셋이라고 정했습니다. `[Length]` 가 없는 컬렉션은 생성기가 첫 묶음인 `[0]` 만 만듭니다. 시트에서는 `[1]`, `[2]` 를 필요한 만큼 이어서 적습니다. 번호는 0 부터 빠짐없이 이어져야 합니다.

## 레코드가 바뀌었을 때

파라미터가 추가되거나 이름이 바뀌거나 `[Length]` 의 값이 달라지면 표준 헤더도 바뀝니다. 헤더를 다시 생성해 시트의 헤더 행을 고칩니다.

시트의 헤더가 레코드와 맞지 않으면 추출기가 알려 줍니다. 어느 헤더가 없는지와 함께 시트의 헤더와 레코드의 헤더를 나란히 보여 줍니다.

```
[Error] 'StudentReport' Excel 파일의 'Grades' 시트 (레코드 StudentRecord): 시트에 'Subjects[0].Subject' 헤더가 없습니다.
헤더 행의 시작 셀: A1
시트 헤더: { Id, Name, 수학과목, Subjects[0].Score, Subjects[1].Subject, Subjects[1].Score, Subjects[2].Subject, Subjects[2].Score }
레코드 헤더: { Id, Name, Subjects[0].Subject, Subjects[0].Score, Subjects[1].Subject, Subjects[1].Score, Subjects[2].Subject, Subjects[2].Score }
```

## 다음에 읽을 것

- 표준 헤더 생성기의 모든 옵션은 [`StaticDataHeaderGenerator`](../reference/tools/StaticDataHeaderGenerator.md) 에서 설명합니다.
- 컬렉션과 중첩 레코드를 선언하는 방법은 [컬렉션](../reference/types/collections.md) 과 [중첩 레코드](../reference/types/nested-records.md) 에서 설명합니다.
- 시트를 고친 뒤 확인하는 방법은 [추출해서 데이터 확인](../guide-data/02-extract.md) 에서 설명합니다.

---

[목차](../README.md)

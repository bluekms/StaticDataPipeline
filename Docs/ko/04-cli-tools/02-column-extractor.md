# 4.2 ExcelColumnExtractor

`ExcelColumnExtractor` 는 Excel 파일들과 C# 레코드 정의를 입력받아, 각 레코드가 요구하는 컬럼만 추려 CSV 로 내보내는 CLI 도구입니다. 빌드 단계에서 한 번 돌리고, Sdp 런타임은 그 CSV 만 읽습니다.

레코드 작업자 시점에서 추출기가 어디에서 등장하는지는 [3.3 첫 레코드 정의하기](../03-usage/03-first-record.md#추출-실행하기) 에서, 데이터 작업자가 푸시 전에 직접 돌려 보는 방법은 [3.1 — 푸시 전에 직접 확인하기](../03-usage/01-record-to-excel.md#푸시-전에-직접-확인하기) 에서 다룹니다. 이 챕터는 도구 자체의 사용법 — 명령 형태, 옵션 전체, 출력 형식, bat 예제 — 에 집중합니다.

Releases 의 실행 파일 하나만 받으면 되고, 도구가 내는 문구의 언어는 OS 의 표시 언어를 따릅니다. 받는 방법과 언어별 문구는 [2. 설치](../02-installation.md#1-github-releases에서-받기) 에 있습니다.

</br></br></br>

## 안에서 무슨 일이 일어나나

추출기는 네 자리 중 **빌드** 자리의 도구로, 두 작업자의 산출물 (Excel, 레코드 `.cs`) 을 처음으로 한자리에 모읍니다. 한 번 실행하면 다음 단계를 차례로 거칩니다.

```mermaid
flowchart TB
    In1["레코드 .cs 폴더"] --> S1
    In2["Excel 폴더"] --> S2
    S1["레코드 스캔 (Roslyn)<br/>선언 정합성 검사"] --> S3
    S2["시트 이름 스캔<br/>파일·시트 ↔ 레코드 매칭"] --> S3
    S3["필수 헤더 검사<br/>레코드가 요구한 컬럼이 시트에 있는가"] --> S4
    S4["필요한 컬럼만 모으기"] --> S5
    S5["셀 값 검사<br/>타입 · enum · Range · Regex · 형식 · Length · CountRange"] --> S6
    S6["키 중복 검사<br/>([Key] 컬럼)"] --> S7
    S7["CSV 쓰기<br/>파일.시트.csv"] --> S8
    S8["실행 중 파일 변경 감지<br/>(추가·삭제·수정은 경고, 시각 역행은 실패)"] --> Out["종료 코드 (성공 0), 로그"]
```

- 어느 단계에서든 실패하면 종료 코드 `1` 로 끝나고, 어느 시트의 어느 컬럼, 어느 값이 문제인지 로그에 남깁니다. 명령줄 인자가 잘못된 경우도 `1` 이며, `--help` 와 `--version` 은 `0` 으로 끝납니다. 로그 파일은 종료 전에 닫힙니다.
- 한 레코드라도 검사에서 실패하면 CSV 는 하나도 쓰지 않습니다.
- Excel 파일이 열려 있어 잠겨 있으면 사본을 떠서 읽습니다. 데이터 작업자가 작업 중에 돌려 봐도 됩니다. 저장하지 않은 내용은 추출되지 않습니다. 다른 프로그램이 파일을 잡고 있어 복사도 할 수 없으면 실패하고 그 파일 이름을 알립니다.
- 실행 중에 `.cs` 나 Excel 파일이 추가·삭제·수정되면 마지막 단계에서 경고합니다. 단, 수정 시각이 실행 시작 시점보다 과거로 바뀐 파일이 있으면 실패합니다. 결과가 어느 시점의 파일을 반영한 것인지 보장하기 위한 장치입니다. 이 검사는 CSV 를 쓴 뒤에 하므로 이때는 CSV 가 이미 만들어져 있습니다.
- 외래 키 값은 검사하지 않습니다. 시트 하나씩 처리하므로 다른 시트의 값을 알지 못합니다 ([3.6 — 외래 키 오류를 머지 전에 잡으려면](../03-usage/06-foreign-keys.md#외래-키-오류를-머지-전에-잡으려면)).

</br></br></br>

## 명령 구조

`ExcelColumnExtractor` 는 단일 명령입니다. 서브 명령 (verb) 이 없습니다.

```bash
ExcelColumnExtractor.exe [옵션...]
```

필수 옵션 세 개로 입력 폴더, Excel 폴더, 출력 폴더를 지정합니다.

```bash
ExcelColumnExtractor.exe ^
  --record-path ./Records ^
  --excel-path ./Excels ^
  --output-path ./Csv
```

</br></br></br>

## 옵션

|옵션|의미|기본값|
|-|-|-|
|`-r`, `--record-path`|레코드 `.cs` 폴더 또는 파일 경로. 폴더면 최상위의 `*.cs` 를 모두 읽습니다|필수|
|`-e`, `--excel-path`|`.xlsx` 파일이 있는 폴더 또는 `.xlsx` 파일 경로. 폴더면 최상위의 `*.xlsx` 를 모두 읽습니다|필수|
|`-o`, `--output-path`|CSV 출력 폴더 경로|필수|
|`-s`, `--start-cell`|헤더 시작 셀 주소 (예: `A1`, `B3`, `C7`). 컬럼 문자는 대소문자를 가리지 않고(`b2` 는 `B2`), 행은 1 이상이어야 합니다|`A1`|
|`-v`, `--version`|출력 버전 — 지정하면 `output-path/version` 하위 폴더에 산출. `--version` 을 첫 번째 인자로 주면 도구 자신의 버전만 출력하고 추출하지 않으므로 다른 옵션 뒤에 둡니다|없음|
|`-f`, `--force`|`--version` 사용 시 해당 폴더에 파일이 이미 있어도 덮어씀|`false`|
|`-l`, `--log-path`|로그 폴더 경로 (그 아래 일자별 `log<날짜>.txt` 가 생성됨)|없음|
|`-m`, `--min-log-level`|최소 로그 레벨 (Verbose, Debug, Information, Warning, Error, Fatal)|Information|

`--record-path` 와 `--excel-path` 에 폴더를 주면 각 폴더 최상위의 `*.cs`, `*.xlsx` 만 읽습니다 (`.xlsx` 확장자의 대소문자는 가리지 않습니다). 하위 폴더, `~$` 로 시작하는 Excel 임시 파일, `.xls` 파일은 읽지 않습니다.

`--excel-path` 에 파일 하나를 줄 때도 `.xlsx` 파일만 받습니다 (확장자의 대소문자는 가리지 않습니다). `.xls`, `.xlsm` 같은 다른 파일을 주면 읽기 전에 실패하고 그 경로를 알립니다. `.xls` 는 Excel 에서 `.xlsx` 로 다시 저장해서 씁니다. 파일 이름만 `.xlsx` 로 바꾼 `.xls` 나 암호가 걸린 `.xlsx` 처럼 속이 xlsx 형식이 아닌 파일은 폴더로 주든 파일로 주든 읽기 전에 실패하고 그 파일 이름을 알립니다. 폴더에 그런 파일이 있으면 레코드가 읽지 않는 파일이어도 실패합니다. Excel 에서 암호 없이 `.xlsx` 로 다시 저장합니다.

`.cs` 파일들은 하나의 컴파일로 묶어 읽으므로 enum 이나 중첩 레코드를 다른 파일에 선언해도 참조할 수 있습니다. 추출기가 아는 타입은 레코드 소스 폴더에 선언된 것과 .NET 기본 라이브러리 (BCL, 예: `System.DayOfWeek`) 의 타입입니다. 소비 프로젝트의 다른 어셈블리에 선언한 타입은 알 수 없으니 레코드 소스 폴더로 옮깁니다. 추출기와 헤더 생성기는 프로젝트의 `ImplicitUsings` 를 모릅니다. BCL enum 은 `System.DayOfWeek` 처럼 전체 이름으로 적거나, 그 파일에 `using System;` 을 두거나, 레코드 소스 폴더에 `global using System;` 을 적은 파일을 둡니다. IDE 가 `System.` 이나 `using System;` 을 필요 없다고 표시해도 지우면 빌드는 되지만 추출이 실패합니다. 같은 이름의 타입을 두 파일에 선언하면 컴파일 오류로 추출이 멈춥니다.

</br></br></br>

## 출력 형식

추출 결과 CSV 는 **`{파일}.{시트}.csv`** 규칙으로 만들어집니다. 이름은 폴더의 파일 이름이 아니라 레코드의 `[StaticDataRecord]` 에 적은 Excel 파일 이름과 시트 이름을 따릅니다. 로더도 같은 이름으로 CSV 를 찾으므로, 파일 이름의 대소문자를 구분하는 서버에서도 추출한 쪽과 로드하는 쪽의 이름이 어긋나지 않습니다.

폴더에 있는 Excel 파일의 이름(확장자 제외)은 레코드에 적은 Excel 파일 이름과 **대소문자까지** 같아야 합니다. Windows 와 macOS 는 파일 이름의 대소문자를 구분하지 않아 탐색기에는 `science.xlsx` 가 보이는데도 추출은 실패하고, 추출기는 Excel 파일 이름의 대소문자가 일치하지 않는다고 알립니다. 추출기가 대신 찾아 주지 않는 것은 시트 이름과 헤더도 대소문자를 구분하고, 대소문자를 구분하는 파일 시스템에서 같은 입력이 다르게 동작하지 않게 하기 위해서입니다.

| Excel 파일 | 시트 | 출력 CSV |
|-|-|-|
| `GameItems.xlsx` | `Items` | `GameItems.Items.csv` |
| `Heroes.xlsx` | `BaseStats` | `Heroes.BaseStats.csv` |

같은 파일·시트를 가리키는 레코드가 여럿이면 CSV 는 하나만 만들어지고 레코드들이 나눠 씁니다. 컬럼은 각 레코드가 요구한 컬럼의 합집합(먼저 처리된 레코드의 컬럼 순서 뒤에 다른 레코드의 새 컬럼)이고, 행은 어느 레코드에든 비어 있지 않은 행의 합집합입니다. 한 레코드에게만 비어 있는 행은 그 레코드의 컬럼이 비어 있는 채로 들어가며, 로드할 때 그 레코드는 자기 컬럼이 모두 빈 행을 건너뜁니다. 추출기가 레코드마다 적용하는 빈 행 제외 규칙과 같은 규칙입니다.

CSV 의 헤더는 시트의 **원본 헤더** 를 그대로 유지합니다. 레코드 측에서 `[ColumnName("Cost")]` 로 다른 파라미터 이름에 매핑하더라도 CSV 에는 시트의 `Cost` 가 들어갑니다. 매핑은 로드 단계에서 처리됩니다.

레코드가 요구하지 않은 컬럼은 CSV 에 포함되지 않습니다. 같은 Excel 을 서버, 클라이언트, 툴이 각자 다른 레코드 정의로 소비할 수 있는 이유가 여기에 있습니다.

CSV 의 컬럼 순서는 시트가 아니라 레코드 선언 (평탄화한 헤더) 순서를 따릅니다. 시트에서 컬럼 순서를 바꿔도 같은 CSV 가 만들어집니다.

CSV 는 BOM 없는 UTF-8 로 저장됩니다. 쉼표, 따옴표, 줄바꿈이 든 셀은 헤더와 본문 모두 RFC 4180 규칙대로 따옴표로 감쌉니다.

</br></br></br>

## 헤더 시작 셀 (`--start-cell`)

`--start-cell` 은 각 시트에서 **헤더 첫 셀이 어디인지** 를 알려줍니다. 그 셀의 다음 행부터 데이터로 간주합니다.

|       | **A**             | **B**    | **C**     | **D**   | **E**        |
|-------|-------------------|----------|-----------|---------|--------------|
| **1** | 아이템 테이블       |          |           |         |              |
| **2** | 최종 수정 2026-05-15 |        |           |         |              |
| **3** | Id                | Name     | Memo      | Price   | Category     |
| **4** | 1                 | Potion   | 회복 아이템 | 100     | Consumable   |

위 시트는 `--start-cell A3` 으로 추출합니다. `1`, `2` 행은 자유 영역 (시트 제목, 변경 이력 등) 이라 무시됩니다.

데이터 행 중 레코드가 요구한 컬럼이 모두 비어 있는 행은 결과에서 제외됩니다. 데이터 사이에 빈 행을 두어도 되고, 레코드가 요구하지 않은 컬럼 (위 예시의 `Memo`) 만 채운 행도 제외됩니다.

옵션을 생략하면 `A1` 에서 시작한다고 가정합니다. 한 프로젝트 안에서는 시작 셀을 하나로 합의해 두는 편이 단순합니다.

</br></br>

### 레코드 단위로 시작 셀 덮어쓰기

대부분의 시트는 같은 위치에서 시작하지만 일부 시트만 다른 위치에서 시작해야 한다면, `[StaticDataRecord]` 의 세 번째 인자에 시작 셀을 적습니다. 이 값이 있으면 `--start-cell` CLI 옵션보다 우선합니다 ([5.2 `[StaticDataRecord]`](../05-advanced/02-attributes.md#attr-staticdatarecord) 참고). `--start-cell` 을 명시했고 그 값이 Attribute 와 다르면 추출기가 어느 쪽을 썼는지 경고 로그로 남깁니다.

```csharp
// 프로젝트 기본은 B3 으로 합의되어 있지만, 이 시트만 A1 에서 시작
[StaticDataRecord("GameItems", "Quests", "A1")]
public sealed partial record QuestRecord(int Id, string Title);
```

CLI 호출은 한 줄로 통일해 두고, 예외만 Attribute 로 표시하는 방식이 시트 수가 늘어났을 때 관리하기 편합니다.

</br></br></br>

## 시트 상태에 대한 경고와 실패

추출기는 셀의 **저장값** 을 읽습니다. 표시 서식은 적용하지 않고, 수식은 읽지 않습니다. 데이터 작업자가 흔히 하는 실수를 아래와 같이 알려 줍니다.

|상황|처리|
|-|-|
|레코드가 가리키는 Excel 파일이 폴더에 없음|실패. 메시지에 Excel 파일 이름을 적습니다. 그 Excel 파일을 읽는 레코드가 여럿이어도 한 번만 알립니다|
|Excel 파일 이름이 레코드와 대소문자만 다름 (`science.xlsx` 와 `Science`)|실패. 메시지에 레코드에 적은 Excel 파일 이름과 폴더의 파일 이름을 함께 적습니다. 파일 이름을 레코드에 맞춥니다. 그 Excel 파일을 읽는 레코드가 여럿이어도 한 번만 알립니다|
|Excel 파일은 있는데 레코드가 가리키는 시트가 없음|실패. 메시지에 그 Excel 파일에 있는 시트 이름을 나열합니다|
|레코드가 가리키는 시트가 숨겨져 있음|실패. 시트를 숨기지 않습니다|
|레코드가 읽는 컬럼에 수식 셀이 있음|실패. 수식 결과를 값으로 붙여 넣거나, 값만 든 결과 컬럼을 따로 두고 그 컬럼을 레코드가 읽게 합니다. 레코드가 읽지 않는 컬럼의 수식은 검사하지 않습니다|
|레코드가 읽는 컬럼의 셀 값 앞뒤에 공백이 있음|경고. 값은 그대로 추출되므로 enum 이나 정수 컬럼이면 그 다음 검사에서 실패합니다. 메시지는 값을 작은따옴표로 감싸 공백이 보이게 합니다|
|레코드가 읽는 컬럼의 숫자 셀에 일반, 텍스트, 날짜 외의 서식 (천 단위 구분, 백분율, 통화 등) 이 있음|경고 (컬럼마다 한 번). 추출은 저장값을 쓰므로 `2%` 로 보이는 셀은 `0.02` 로 추출됩니다. 서식을 일반으로 바꾸거나 텍스트로 입력합니다|
|헤더만 있거나 모든 행이 비어 있음|정보 로그. 헤더 줄만 있는 CSV 가 만들어지고 로드하면 0행 테이블이 됩니다|
|강타입 래퍼 헤더가 축약형 (`Id`, `Ids[0]`) 과 확장형 (`Id.Value`, `Ids[0].Value`) 으로 함께 있음|실패. 하나만 남깁니다|
|헤더가 레코드와 대소문자만 다름 (`itemId` 와 `ItemId`)|실패. 메시지에 레코드 헤더와 시트 헤더를 함께 적습니다|

날짜 셀은 서식으로만 날짜임을 알 수 있으므로 서식 경고 대상이 아닙니다. 날짜 셀과 시각만 입력한 셀은 그 컬럼의 `[DateTimeFormat]` (예: `yyyy-MM-dd`, `HH:mm`) 으로 변환되며, 형식이 셀의 시각이나 초를 담지 못하면 실패합니다 ([3.1](../03-usage/01-record-to-excel.md) 참고).

</br></br></br>

## 버전 폴더 (`--version`, `--force`)

`--version` 을 지정하면 출력이 `output-path/<version>/` 하위 폴더에 모입니다. 빌드 번호나 데이터 패치 번호로 산출물을 분리해 두고 싶을 때 씁니다.

```bash
ExcelColumnExtractor.exe ^
  --record-path ./Records ^
  --excel-path ./Excels ^
  --output-path ./Csv ^
  --version 1.2.3
```

결과:

```
Csv/
└── 1.2.3/
    ├── GameItems.Items.csv
    ├── Heroes.BaseStats.csv
    └── ...
```

</br></br>

### 버전 문자열을 정할 때 주의할 점

같은 버전 폴더에 이미 파일이 있으면 추출은 **오류로 중단** 됩니다 (의도치 않은 덮어쓰기 방지). 따라서 버전 문자열은 **한 번 만들어지면 다시 같은 값이 나오지 않는 식별자** 여야 합니다.

날짜만 쓰는 식별자 (`2026-05-18`) 는 같은 날 여러 번 추출하는 흐름에서 매번 충돌하므로 적합하지 않습니다. 권장되는 식별자는 다음과 같습니다.

- **SemVer + 빌드 메타데이터** — `1.2.3-build.42`, `1.2.3+commit.a1b2c3d`
- **CI 빌드 번호** — `$(Build.BuildNumber)`, `${{ github.run_number }}` 등 CI 가 매 빌드마다 증가시키는 값
- **날짜 + 빌드 카운터** — `2026-05-18.42` (같은 날의 N 번째 빌드)
- **커밋 해시** — `a1b2c3d` (PR/머지 단위로 산출물을 보관할 때)

같은 버전 폴더에 의도적으로 다시 추출해야 한다면 (예: 디버깅 목적으로 같은 빌드를 재생성) `--force` 를 추가합니다.

```bash
ExcelColumnExtractor.exe ^
  --record-path ./Records ^
  --excel-path ./Excels ^
  --output-path ./Csv ^
  --version 1.2.3 ^
  --force
```

`--version` 을 지정하지 않으면 충돌 검사가 동작하지 않으므로 `--force` 도 의미가 없습니다 — 곧바로 `output-path` 에 산출하며 같은 이름의 파일은 그대로 덮어씁니다. 로컬 개발에서는 `--version` 없이 돌리고, CI/배포 산출물에서는 `--version` 으로 분리하는 식이 일반적입니다.

</br></br></br>

## 실행 예시

### 기본

```bash
ExcelColumnExtractor.exe ^
  --record-path ./Records ^
  --excel-path ./Excels ^
  --output-path ./Csv
```

### 시작 셀 합의가 `B3` 인 프로젝트

```bash
ExcelColumnExtractor.exe ^
  --record-path ./Records ^
  --excel-path ./Excels ^
  --output-path ./Csv ^
  --start-cell B3
```

### 빌드 버전별로 산출물 분리

```bash
ExcelColumnExtractor.exe ^
  --record-path ./Records ^
  --excel-path ./Excels ^
  --output-path ./Csv ^
  --start-cell B3 ^
  --version 1.2.3-build.42
```

### 로그를 파일로 남기며 상세하게

```bash
ExcelColumnExtractor.exe ^
  --record-path ./Records ^
  --excel-path ./Excels ^
  --output-path ./Csv ^
  --log-path ./Logs ^
  --min-log-level Debug
```

</br></br></br>

## bat 으로 묶어 두기

추출기는 빌드 단계에서 자주 호출되므로 bat 으로 묶어 두면 편합니다.

```bat
@echo off
ExcelColumnExtractor.exe ^
  --record-path .\Records ^
  --excel-path .\Excels ^
  --output-path .\Csv ^
  --start-cell B3
if errorlevel 1 (
  echo Extract failed.
  pause
  exit /b 1
)
echo Extract succeeded.
pause
```

추출 실패 시 종료 코드가 0 이 아니므로 `errorlevel` 로 분기할 수 있습니다.

같은 명령을 GitHub Actions 같은 CI 의 한 스텝으로 등록해 두면 빌드 과정에 그대로 통합됩니다. 추출 실패 시 종료 코드가 0 이 아니므로 그대로 워크플로우 실패로 이어져, 잘못된 데이터가 머지되기 전에 드러납니다.

</br></br></br>

## 권장 워크플로우

1. 한 프로젝트 안에서 `--start-cell` 위치를 하나로 합의합니다 (예: `B3` — `A` 컬럼과 `1`, `2` 행은 시트 자유 영역).
2. 빌드 파이프라인에 추출기 호출을 한 단계로 둡니다.
3. 산출 CSV 는 런타임 빌드 출력 폴더로 복사되어 `StaticDataManager.LoadAsync` 가 읽습니다 ([3.5](../03-usage/05-static-data-manager.md) 참고).
4. 빌드 버전을 데이터에 기록해 두고 싶다면 `--version` 으로 출력 폴더를 분리합니다.

CI 스텝은 보통 다음 순서로 묶습니다. 로컬 bat 은 같은 명령을 `--version` 없이 돌리는 것으로 충분합니다.

```mermaid
flowchart LR
    A["체크아웃<br/>(Excel + 레코드 .cs)"] --> B["ExcelColumnExtractor<br/>--version 빌드번호"]
    B --> C["dotnet build<br/>(Sdp.SourceGenerator 진단)"]
    C --> D["로드 테스트<br/>LoadAsync on CSV"]
    D --> E["아티팩트<br/>CSV/빌드번호 + 어셈블리"]
```

- 추출이 앞에 오므로 Excel 쪽 결함 (헤더, 셀 값) 이 가장 먼저 드러납니다.
- `dotnet build` 는 레코드 선언 결함을 `SDPxxxx` 로 멈춥니다.
- 로드 테스트는 추출기가 검사하지 않는 외래 키 값과 `Validate`, 뷰 빌드를 거릅니다 ([3.6](../03-usage/06-foreign-keys.md#외래-키-오류를-머지-전에-잡으려면)).
- 산출 CSV 를 저장소에 커밋하는 대신 빌드 번호별 아티팩트로 두면, 배포본이 어느 데이터 버전으로 만들어졌는지 `--version` 폴더 이름으로 추적할 수 있습니다.

추출 자체에서 거르는 검증은 다음과 같습니다.

- **레코드 스키마 결함** — 추출기가 Roslyn 으로 `.cs` 파일을 파싱해 잘못된 Attribute 사용, 지원하지 않는 타입 등을 잡습니다 (IDE 빌드 시점이 아니라 추출기 실행 시점에 동작).
- **헤더 누락** — 레코드가 요구한 컬럼이 시트에 없을 때. 강타입 래퍼 컬럼은 표준 헤더가 없으면 `{헤더}.{래퍼 안쪽 파라미터의 헤더 이름}` (예: `Id.Value`) 으로 한 번 더 찾고, 그렇게 찾은 컬럼은 CSV 헤더도 `Id.Value` 처럼 시트의 이름으로 나갑니다.
- **헤더 중복** — 레코드의 헤더 두 개가 시트의 같은 컬럼을 가리킬 때, 또는 레코드가 요구하는 헤더가 시트에 두 번 있을 때.
- **셀 값-타입 호환성** — `[Range]`, `[RegularExpression]`, `[DateTimeFormat]`, `[Length]`, `[CountRange]`, enum 멤버 등 셀 값이 레코드의 타입/Attribute 와 어긋날 때.
- **컬럼 사이의 규칙** — `[GreaterThan]` 같은 두 컬럼 비교가 어긋날 때, `[Interval]` 구간이 겹치거나 비어 있을 때.
- **키 중복** — `[Key]` 가 붙은 컬럼의 시트 내 값 중복.

외래 키 (`[ForeignKey]`, `[SwitchForeignKey]`) 검증은 추출 단계가 아니라 런타임 (`LoadAsync`) 에서 일어납니다 ([3.6](../03-usage/06-foreign-keys.md) 참고).

---

[← 이전: 4.1 StaticDataHeaderGenerator](./01-header-generator.md) | [목차](../README.md) | [다음: 5.1 지원 타입 (Schemata) →](../05-advanced/01-schemata.md)

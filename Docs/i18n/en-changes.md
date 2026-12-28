# 영어 변경 목록

영어 문서(Docs/en)를 바꾼 내역을 작업마다 적습니다. 나머지 언어는 한글 문서를 기준으로 옮기되 한글이 여러 뜻으로 읽히는 곳은 영어 문서가 고른 뜻을 따르므로, 영어에서 달라진 곳을 여기서 확인합니다. 새 작업은 위에 추가합니다.

## 2026-12-29 enum 컬럼의 숫자 규칙을 그림으로 바꾼 변경

|문서|구간|내용|
|-|-|-|
|guide-data/01-sheet.md|"Designing the data schema" 의 표, enum 컬럼 행|키 컬럼이 enum 이면 이름을 적을지 숫자를 적을지도 정한다는 문장을 넣었다|
|guide-data/01-sheet.md|"enum columns" 의 셋째 문단|숫자를 적을 수 있는 컬럼을 설명하던 문장들을 세 문장으로 바꾸고 그 아래에 그림 `images/enum-number-flow.svg` 를 넣었다. 키 컬럼을 숫자를 적는 컬럼으로 정할 수 있고, 이름을 적을지 숫자를 적을지는 스키마를 설계할 때 컬럼마다 정하며, 셀에는 정한 대로 적는다는 내용이다. 키 컬럼을 설명하는 문장은 그림 아래의 문단으로 옮겼고 글자는 그대로다|
|guide-data/images/enum-number-flow.svg|새 그림|enum 컬럼의 셀에 숫자를 적을 수 있는지 확인하는 순서|
|reference/types/images/enum-cell-number-flow.svg|새 그림|한글 참조 문서 strongly-typed-wrappers.md 의 그림. 영어 참조 문서는 아직 없고 그림만 먼저 두었다|

데이터 작업자가 셀마다 이름과 숫자를 마음대로 고르는 것으로 읽히지 않아야 한다. 그래서 시트 작성 문서 그림의 '이름과 숫자 가운데 스키마에서 정한 쪽' 은 정한 쪽이 앞에 오도록 'Whichever the schema decides: a name or a number' 로, '숫자로 정했다면' 은 주어가 데이터 작업자로 읽히지 않도록 'If a number was decided', 대체 글에서는 'If the schema decides on a number' 로 옮겼다. 본문의 '정한 대로 적습니다' 는 같은 문서의 'exactly as decided' 를 따랐다. 표의 '키 컬럼이 enum 이면' 은 이 문서의 낱말에 맞춰 'If a key column is an enum column' 이다. 참조 문서 그림의 '멤버 이름, 숫자 모두 가능', '멤버 이름만 가능' 은 앞선 표의 꼴에 맞춰 'Accepts a member name or a number', 'Accepts only a member name' 으로 옮겼다. '가리키는 키 컬럼과 같은 규칙' 의 가리키는 컬럼은 가리킴을 받는 쪽이라 'the key column that it points to' 이고 규칙은 다른 문장처럼 복수 'the same rules' 다. '키 컬럼인가' 는 위 상자가 셀이라 it 이 셀로 읽히므로 주어를 적어 'Is the column a key column?' 으로 옮겼다. 참조 문서 그림의 '가리키는 컬럼' 도 받는 쪽이라 'the target column' 이고, '로드할 때 검사' 는 본문처럼 Sdp 를 주어로 적었다.

## 2026-12-29 enum 키 컬럼이 숫자를 받는 데 따른 변경

|문서|구간|내용|
|-|-|-|
|guide-code/02-foreign-keys.md|"Pointing to a table whose key is an enum" 의 첫 문단|외래 키 컬럼의 셀을 가리키는 컬럼의 셀과 같은 규칙으로 읽는다는 문장과 키를 가리키는 컬럼도 이름과 숫자를 받는다는 문장을 넣었다|
|guide-code/02-foreign-keys.md|같은 절의 표, `SkillId` 행과 `string` 행|`SkillId` 컬럼도 `1002` 를 적을 수 있고 선언하지 않은 숫자 `1003` 도 적을 수 있다고 고쳤다. `string` 행에 추출할 때와 로드할 때의 차이를 넣었다|
|guide-code/02-foreign-keys.md|같은 절의 마지막 목록 항목|항목 하나를 둘로 바꿨다. enum 을 감싼 강타입 래퍼 키, 키로 쓰는 enum 의 멤버 값과 `SDP0037`|
|guide-code/02-foreign-keys.md|새 절 "Pointing to an enum column that is not the key"|문단 하나, 세 행짜리 표, 목록 세 항목을 넣었다|
|guide-data/01-sheet.md|"enum columns" 의 끝|키 컬럼이 enum 이면 숫자를 적을 수 있다는 문단과 숫자를 적었는데 오류가 날 때의 문단을 넣었다|
|guide-data/02-extract.md|"Common errors" 의 표|enum 멤버 오류 행의 원인에 숫자를 적은 경우를 넣고 그 아래에 키 enum 의 오류 행을 넣었다|

오류 문구는 영문 리소스의 모양 그대로다: `Value 'Lightning' in cell A3 ('Id') must be a member of enum 'SkillId' or an integer of its underlying type (int).`

한글의 '가리키는 컬럼' 은 두 뜻으로 읽힌다. 두 표의 칸과 "그 숫자의 멤버가 가리키는 컬럼에 있어야 합니다", "가리키는 컬럼에 `[Key]` 가 있을 때만" 에서는 가리킴을 받는 컬럼(the column that it points to)으로, "가리키는 컬럼에도 멤버 이름을 적습니다" 에서는 가리키는 쪽 컬럼(the column that points to it)으로 옮겼다. 대명사가 멤버나 숫자로 읽히는 자리는 the numeric column, the foreign key 로 풀어 적었다.

표의 '멤버 이름만 가능', '`1002` 는 불가능' 은 'Accepts only a member name', 'Does not accept `1002`' 로 옮겼다. '로드할 때 검사합니다' 는 같은 문서의 다른 문장처럼 'Sdp checks' 를 주어로 적었다. '래퍼가 감싼 enum' 은 46행의 'the type that the wrapper holds' 에 맞춰 'a strongly typed wrapper that holds an enum' 이다.

이 문서에는 이번 작업 전부터 옮기지 않은 구간이 둘 남아 있다(강타입 래퍼 링크, 중첩 레코드의 `[SwitchForeignKey]` 문장). 그래서 guide-code/02-foreign-keys.md 의 번역 기준은 고치지 않았다.

## 2026-12-26 enum 멤버의 값 진단에 따른 변경

|문서|구간|내용|
|-|-|-|
|guide-code/02-foreign-keys.md|"When the target table has an enum key" 의 마지막 목록 항목|enum 멤버의 값을 적어 두라는 권고를 꼭 적어야 한다는 문장으로 바꾸고 `string` 컬럼, 멤버를 추가하는 경우, 빌드 오류 `SDP0037` 과 `SDP0233` 을 넣었다|

'빌드가 오류로 멈춥니다' 는 같은 문서의 다른 문장처럼 'the build fails with error' 로 옮겼다.

## 2026-12-24 추출기가 오류를 모두 알리는 데 따른 변경

|문서|구간|내용|
|-|-|-|
|guide-data/02-extract.md|"How to read errors" 의 첫 문단, 출력 예, 예 아래 문장과 문단|추출기가 찾은 오류를 모두 알린다는 문장을 넣고 출력 예를 오류 세 줄로 바꿨다. 예 아래 문단은 목록 세 항목으로 바꿨다|

오류 문구는 영문 리소스의 모양 그대로다. 한글 예의 '사천' 은 'four thousand' 로 적었다. 윤문에서 목록 셋째 항목의 세미콜론을 마침표로 바꿔 문장을 둘로 나눴다.

## 2026-12-24 키 중복 오류의 예 추가

|문서|구간|내용|
|-|-|-|
|guide-data/02-extract.md|"Common errors" 의 표, 키 중복 행 아래|글자가 달라도 같은 값으로 읽히는 키 중복의 예를 한 행 넣었다|

오류 문구는 영문 리소스의 모양 그대로다: `Duplicate key 'Id' = '1', '01' (rows 2, 4).`

## 2026-12-24 로드 실패 로그에 따른 변경

|문서|구간|내용|
|-|-|-|
|guide-code/03-load.md|"When a load fails" 의 catch 예제와 바로 아래 문장, 목록의 셋째 항목|예제를 `messages` 모양으로 바꿨다. Sdp 가 오류를 `Error` 로그 한 건으로 남기므로 `catch` 에서 다시 남기지 않는다고 적었다|
|guide-code/03-load.md|"Logs" 의 표와 표 아래|`Warning` 행을 `Error`, `Warning`(취소) 두 행으로 바꿨다. 로그 예와 목록 세 항목을 넣었다|
|guide-code/02-foreign-keys.md|catch 예제와 바로 아래|예제를 `messages` 모양으로 바꾸고 아래에 문단 하나를 넣었다|

로그 문구는 영문 리소스 그대로다: `LoadAsync failed after 12 ms, errors: 2`, `LoadAsync canceled after 12 ms`. "로그 한 건" 은 one log entry, 그 안의 줄은 line 으로 적었다.

## 2026-12-24 리소스 작업에 따른 변경

|문서|구간|내용|
|-|-|-|
|reference/installation.md|Releases 에서 받는 파일의 `net10.0` 행, "Sdp 가 내는 오류 문구의 언어" 두 문단|언어 폴더에 `zh-Hant` 를 더하고 문구의 언어에 Traditional Chinese 를 더했다. 한글 문서의 같은 구간이 바뀌었다|

영문 리소스에서 바뀐 문구 3개(numbered headers, 옥스퍼드 쉼표 2곳)는 영어 문서가 인용하지 않아 문서는 그대로다.

## 2026-12-24 첫 번역 (기준: main 890fa4621c66b74f6ee969571be5eb8d746b7241)

옛 구성의 Docs/en(01-introduction, 02-installation, 03-usage, 04-cli-tools, 05-advanced, 06-license, quickstart)을 지우고 Docs/ko 와 같은 구성으로 전부 새로 옮겼습니다.

### 새로 옮긴 문서

|문서|구간|
|-|-|
|README.md|전체. 첫 문단 아래에 AI 번역 안내 문단을 추가|
|01-getting-started.md|전체|
|02-introduction.md|전체|
|guide-data/01-sheet.md|전체|
|guide-data/02-extract.md|전체|
|guide-common/standard-header.md|전체|
|guide-code/01-record-and-table.md|전체|
|guide-code/02-foreign-keys.md|전체|
|guide-code/03-load.md|전체|
|guide-code/04-views.md|전체|
|guide-code/05-build-pipeline.md|전체|
|guide-code/06-unity.md|전체|
|guide-code/06a-unity-setup-6.md|전체|
|guide-code/06b-unity-setup-before-6.md|전체|
|guide-code/07-dependency-injection.md|전체|
|reference/installation.md|전체|
|그림 12개 (images, guide-data/images, guide-code/images)|글자와 글꼴 이름|

루트 README.md 도 Docs/en/README.md 와 같은 구성으로 바꿨습니다.

### 한글 문서와 일부러 다르게 둔 곳

|곳|한글 문서|영어 문서|이유|
|-|-|-|-|
|인용한 오류, 로그, 예외 문구 전부|한글 문구|영문으로 실행해 얻은 문구|문서의 예는 그 언어의 실제 출력을 싣는다|
|guide-code/02-foreign-keys.md, 03-load.md, guide-data/02-extract.md 의 "이 문서의 예는 한글입니다"|한글|The examples in this document are in English|예가 영문이다|
|guide-code/03-load.md 의 로그 표|`… 완료 (12ms)` 꼴|`LoadAsync completed in 12 ms` 꼴|영문 로그 문구의 모양이 다르다. 숫자는 한글 문서의 값을 따랐다|
|guide-code/02-foreign-keys.md 의 "문구는 고쳐야 할 Excel 파일과 시트의 이름으로 시작합니다"|Excel 파일, 시트 순서|the names of the sheet and the workbook|영문 문구는 시트가 먼저 나온다(`Sheet 'Quests' of workbook 'GameItems'`)|
|언어를 늘어놓는 곳 (reference/installation.md 의 표와 문장, guide-data/02-extract.md)|한국어, 영어, 일본어, 중국어(간체, 번체)|English, Chinese (Simplified, Traditional), Japanese, Korean|그 문서의 언어를 맨 앞에 둔다. 표의 행 수는 같다|
|예제 코드의 예외 문구, 예제 시트의 셀 값과 메모|한글|영어로 옮김 (`five thousand`, `MathSubject`, `Healing item` 등)|예제의 글자는 그 언어로 옮긴다. 셀 값과 헤더가 되비치는 출력은 옮긴 값으로 다시 실행해 얻었다|
|Excel 파일|Excel 파일|workbook|기존 낱말 표가 일부러 정한 낱말이다. 제품이나 형식을 말할 때만 Excel|
|01-getting-started.md 의 단계 제목|명사 (1. 설치, 2. 레코드 선언)|명령형 (1. Install, 2. Declare the records)|영어 따라 하기 문서의 관례|

### 한글이 여러 뜻으로 읽혀 영어에서 뜻을 고른 곳

|곳|한글|영어가 고른 뜻|
|-|-|-|
|guide-code/01-record-and-table.md "조건은 … 둘 다 검사합니다"|주어가 없다|The conditions are checked both when the CSV is extracted and when the data is loaded (추출은 추출기가, 로드는 Sdp 가 한다)|
|guide-code/03-load.md 로드 흐름 그림의 대체 글 "테이블마다 CSV 읽기와 검사, 외래 키 검사, … 를 차례로 통과하면"|테이블마다 세 가지를 모두 통과한다고도 읽힌다|"테이블마다" 는 CSV 읽기와 검사에만 걸린다|
|guide-code/05-build-pipeline.md "없으면 만듭니다"|주어가 없다|추출기(또는 헤더 생성기)가 폴더를 만든다|
|guide-code/05-build-pipeline.md "`latest` 에 머지하기 전에는 이 검사를 통과하라고 요구하지 않습니다"|설명으로도 지시로도 읽힌다|구성 예의 설명 (This setup does not require …)|
|guide-code/05-build-pipeline.md "코드가 먼저 바꾼 경우에도"|주어가 흐리다|코드 쪽이 이름을 먼저 바꾼 경우|
|guide-code/05-build-pipeline.md "저장소에 올려", "보관소에 올리고"|둘 다 올리다|저장소는 submit, 보관소는 upload|
|guide-code/06-unity.md "확인했습니다"|확인한 주체가 없다|수동태 (was confirmed)|

### 대조 점검에서 고친 것

대조 점검에서 37곳을 고쳤습니다(문서 35곳, 그림 2곳).

|종류|수|예|
|-|-|-|
|뜻|7|"Sdp checks the conditions both when it extracts the CSV" 를 "The conditions are checked both when the CSV is extracted" 로 (추출은 추출기가 한다). "If the CSV changed after extraction" 을 "Even if …" 로. "In the sheet of the workbook" 을 "In the corresponding sheet of the workbook" 으로(해당 시트가 빠졌음)|
|용어|6|단계 이름 "At run time" 을 "At runtime" 으로. 고정을 "fix", "keep" 에서 "lock" 으로. "the source generator makes" 를 "generates" 로|
|자연스러움|22|"Decide a marker" 를 "Decide on a marker" 로. "goes unchanged to the caller" 를 "propagates unchanged to the caller" 로|
|그림|2|unity-setup-flow.svg 의 단계 글자를 13px 로. merge-order-rename.svg 의 "CSV extraction fails" 를 "Extraction fails" 로 줄임|

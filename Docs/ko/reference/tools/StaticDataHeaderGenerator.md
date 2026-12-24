# `StaticDataHeaderGenerator`

표준 헤더 생성기입니다. 레코드 `.cs` 파일을 읽어 시트에 적을 표준 헤더를 Markdown 문서로 만듭니다. Excel 파일은 읽지 않습니다. 표준 헤더의 규칙과 시트에 붙여 넣는 방법은 [표준 헤더 생성과 사용](../../guide-common/standard-header.md) 에서 설명합니다.

## 명령

|명령|뜻|
|-|-|
|`header`|레코드 하나의 헤더를 만듭니다|
|`all-header`|`[StaticDataRecord]` 를 붙인 모든 레코드의 헤더를 만듭니다|
|`help`|명령의 목록을 보여 줍니다. `--help` 로 적어도 같습니다|
|`version`|도구의 버전을 보여 줍니다. `--version` 으로 적어도 같습니다|

실행 파일 이름은 Windows 기준입니다. Linux 에서는 `StaticDataHeaderGenerator` 로 바꿉니다. 실행 파일은 추출기와 같은 도구 zip 에 들어 있고 받는 방법은 [설치](../installation.md#도구-설치) 에서 설명합니다.

## `header`

```bash
./StaticDataHeaderGenerator.exe header --record-path ./Records --record-name StudentRecord --output-file ./Headers/Student.md
```

|인자|뜻|
|-|-|
|`header`|레코드 하나의 헤더를 만드는 명령|
|`--record-path`|레코드 `.cs` 파일이 있는 폴더|
|`--record-name`|헤더를 만들 레코드의 이름|
|`--output-file`|헤더를 쓸 Markdown 파일. 생략하면 콘솔에만 출력합니다|

모든 인자는 다음과 같습니다.

|인자|짧은 이름|필수|기본값|뜻|
|-|-|-|-|-|
|`--record-path`|`-r`|예||레코드를 선언한 C# 파일이나 그 파일이 든 폴더의 경로|
|`--record-name`|`-n`|예||헤더를 만들 레코드의 이름. 이름이 겹치면 네임스페이스를 포함한 전체 이름|
|`--separator`|`-s`|아니요|`\t`|헤더를 한 줄로 이을 때 쓰는 구분자. 탭은 `\t` 로 적습니다|
|`--output-file`|`-o`|아니요||헤더를 쓸 파일의 경로. 생략하면 콘솔에만 출력합니다|
|`--log-path`|`-l`|아니요||로그 파일을 쓸 폴더의 경로. 생략하면 콘솔에만 출력합니다|
|`--min-log-level`|`-m`|아니요|`Information`|최소 로그 레벨. `Verbose`, `Debug`, `Information`, `Warning`, `Error`, `Fatal` 가운데 하나|
|`--help`||아니요||인자 설명을 보여 주고 끝냅니다|

- `--record-name` 은 `[StaticDataRecord]` 를 붙인 레코드 가운데에서 찾습니다. 그런 이름의 레코드가 없으면 실패합니다.
- 같은 이름의 레코드가 여러 네임스페이스에 있으면 실패하고 후보의 전체 이름을 알려 줍니다. 이때는 네임스페이스를 포함한 전체 이름을 지정합니다.
- 헤더는 `--output-file` 을 지정해도 콘솔에 함께 출력합니다.

## `all-header`

```bash
./StaticDataHeaderGenerator.exe all-header --record-path ./Records --output-file ./Headers/AllHeaders.md
```

|인자|뜻|
|-|-|
|`all-header`|`[StaticDataRecord]` 를 붙인 모든 레코드의 헤더를 만드는 명령|
|`--record-path`|레코드 `.cs` 파일이 있는 폴더|
|`--output-file`|헤더를 쓸 Markdown 파일|

모든 인자는 다음과 같습니다.

|인자|짧은 이름|필수|기본값|뜻|
|-|-|-|-|-|
|`--record-path`|`-r`|예||레코드를 선언한 C# 파일이나 그 파일이 든 폴더의 경로|
|`--separator`|`-s`|아니요|`\t`|헤더를 한 줄로 이을 때 쓰는 구분자. 탭은 `\t` 로 적습니다|
|`--output-file`|`-o`|아니요||헤더를 쓸 파일의 경로. 생략하면 콘솔에만 출력합니다|
|`--log-path`|`-l`|아니요||로그 파일을 쓸 폴더의 경로. 생략하면 콘솔에만 출력합니다|
|`--min-log-level`|`-m`|아니요|`Information`|최소 로그 레벨. `Verbose`, `Debug`, `Information`, `Warning`, `Error`, `Fatal` 가운데 하나|
|`--help`||아니요||인자 설명을 보여 주고 끝냅니다|

- 파일 하나에 레코드마다 절이 하나씩 만들어집니다.
- `--output-file` 을 지정하면 헤더는 파일에만 씁니다. 콘솔에는 헤더 대신 레코드마다 완료 문구와 저장한 파일의 경로가 나옵니다.

## 두 명령에 공통인 규칙

### `--record-path`

- 폴더를 지정하면 그 폴더 바로 아래의 `.cs` 파일을 모두 읽습니다. 하위 폴더는 읽지 않습니다.
- `[StaticDataRecord]` 를 붙인 레코드가 하나도 없거나 모두 `[Ignore]` 가 붙어 있으면 실패합니다.
- 레코드 선언에 오류가 있으면 오류마다 한 줄씩 알리고 실패합니다.

### `--output-file`

- 확장자를 생략하면 `.md` 를 붙입니다. `./Headers/Student` 는 `./Headers/Student.md` 가 됩니다.
- 파일을 둘 폴더가 없으면 만듭니다.
- 같은 이름의 파일이 있으면 덮어씁니다.

### `--separator`

- `\t` 는 탭, `\n` 과 `\r` 은 줄바꿈 문자(LF, CR)로 바꾸어 씁니다.
- 구분자에 따라 한 줄로 이은 헤더의 제목이 달라집니다.

|구분자|제목|
|-|-|
|탭 (`\t`)|`Headers (TSV)`|
|쉼표 (`,`)|`Headers (CSV)`|
|그 밖|`Headers`|

- 헤더 이름에 구분자가 들어 있으면 한 줄로 이을 수 없으므로 실패합니다. 다른 구분자를 지정하거나 `[ColumnName]` 에 적은 이름을 바꿉니다.

## 출력

레코드마다 다음 내용이 나옵니다. 전체 예는 [헤더 생성](../../guide-common/standard-header.md#헤더-생성) 에 있습니다.

|항목|내용|
|-|-|
|`Excel File`|`[StaticDataRecord]` 의 첫 인자에 `.xlsx` 를 붙인 파일 이름|
|`Sheet Name`|`[StaticDataRecord]` 의 둘째 인자인 시트 이름|
|`Headers (List)`|헤더를 한 줄에 하나씩 적은 목록|
|`Headers (TSV)`|헤더를 구분자로 이은 한 줄. 시트에 붙여 넣을 때 씁니다|

- 헤더는 레코드의 파라미터를 선언한 순서대로 나옵니다.
- 컬렉션의 헤더가 몇 묶음 만들어지는지는 `[Length]` 에 따라 달라집니다. [컬렉션의 개수와 헤더](../../guide-common/standard-header.md#컬렉션의-개수와-헤더) 에서 설명합니다.

## 종료 코드

|종료 코드|뜻|
|-|-|
|`0`|성공했습니다. `--help` 로 인자 설명만 본 경우도 `0` 입니다|
|`1`|실패했습니다. 레코드에 오류가 있거나, 인자가 잘못되었거나, 명령을 지정하지 않았습니다|

## 로그와 문구의 언어

- 로그는 콘솔에 출력합니다. 줄마다 시각과 레벨이 앞에 붙습니다.
- `--log-path` 로 폴더를 지정하면 같은 내용을 파일로도 남깁니다. 파일은 그 폴더에 날짜별로 하나씩 만들어지고 이름은 `log` 로 시작하는 `.txt` 입니다.
- 로그와 `--help` 의 문구는 OS 의 표시 언어를 따릅니다. 한국어, 영어, 일본어, 중국어(간체, 번체)로 나오고 그 밖의 언어에서는 영문으로 나옵니다. 한 언어로 고정하는 방법은 [도구가 내는 문구의 언어](../installation.md#도구가-내는-문구의-언어) 에서 설명합니다.
- 만들어진 Markdown 문서의 제목과 항목 이름은 표시 언어와 상관없이 영문입니다.

## 함께 읽을 것

- [표준 헤더 생성과 사용](../../guide-common/standard-header.md)
- [빌드 파이프라인 구성 방법](../../guide-code/05-build-pipeline.md#선택-표준-헤더-파일-갱신)
- [`ExcelColumnExtractor`](./ExcelColumnExtractor.md)
- [컬렉션](../types/collections.md), [중첩 레코드](../types/nested-records.md)
- [설치](../installation.md)

---

[목차](../../README.md)

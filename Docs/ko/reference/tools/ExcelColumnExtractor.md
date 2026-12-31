# `ExcelColumnExtractor`

추출기입니다. 레코드 `.cs` 파일과 Excel 파일을 읽어 헤더와 셀 값을 검사하고, 레코드에 있는 컬럼만 CSV 로 추출합니다. 처음이라면 [추출해서 데이터 확인](../../guide-data/02-extract.md) 을 먼저 읽어 보세요.

## 실행

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv
```

|인자|뜻|
|-|-|
|`--record-path`|레코드 `.cs` 파일이 있는 폴더|
|`--excel-path`|Excel 파일이 있는 폴더|
|`--output-path`|CSV 를 쓸 폴더|

실행 파일 이름은 Windows 기준입니다. Linux 에서는 `ExcelColumnExtractor` 로 바꿉니다. 받는 방법은 [설치](../installation.md#도구-설치) 에서 설명합니다.

## 인자

|인자|짧은 이름|필수|기본값|뜻|
|-|-|-|-|-|
|`--record-path`|`-r`|예||레코드를 선언한 C# 파일이나 그 파일이 든 폴더의 경로|
|`--excel-path`|`-e`|예||xlsx 파일이나 xlsx 파일이 든 폴더의 경로|
|`--output-path`|`-o`|예||CSV 파일을 쓸 폴더의 경로|
|`--version`|`-v`|아니요||출력 폴더 아래에 만들 하위 폴더 이름. 지정하면 CSV 파일을 그 폴더에 씁니다|
|`--force`|`-f`|아니요|`false`|`--version` 으로 지정한 폴더에 파일이 이미 있어도 덮어씁니다|
|`--start-cell`|`-s`|아니요|`A1`|헤더가 시작하는 셀의 주소. `A1`, `C7` 처럼 적습니다|
|`--log-path`|`-l`|아니요||로그 파일을 쓸 폴더의 경로. 생략하면 콘솔에만 출력합니다|
|`--min-log-level`|`-m`|아니요|`Information`|최소 로그 레벨. `Verbose`, `Debug`, `Information`, `Warning`, `Error`, `Fatal` 가운데 하나|
|`--help`||아니요||인자 설명을 보여 주고 끝냅니다|

### `--record-path`

- 폴더를 지정하면 그 폴더 바로 아래의 `.cs` 파일을 모두 읽습니다. 하위 폴더는 읽지 않습니다.
- `[StaticDataRecord]` 를 붙인 레코드가 하나도 없거나 모두 `[Ignore]` 가 붙어 있으면 실패합니다.
- 레코드 선언에 오류가 있으면 오류마다 한 줄씩 알리고 실패합니다.

### `--excel-path`

- 폴더를 지정하면 그 폴더 바로 아래의 `.xlsx` 파일을 모두 읽습니다. 하위 폴더는 읽지 않습니다. 확장자의 대소문자는 가리지 않습니다.
- Excel 이 파일을 열어 둘 때 만드는 `~$` 로 시작하는 파일은 읽지 않습니다.
- 파일 하나를 지정할 때는 `.xlsx` 파일이어야 합니다. `.xls` 파일은 읽지 않습니다.
- 이름만 `.xlsx` 인 xls 파일이나 암호가 걸린 파일은 읽지 못하고 실패합니다.
- Excel 파일을 열어 둔 채로 실행해도 됩니다. 저장한 내용만 추출됩니다.

### `--output-path`

- 폴더가 없으면 만듭니다.
- 시트마다 `{파일}.{시트}.csv` 를 씁니다. `[StaticDataRecord("GameItems", "Items")]` 의 CSV 는 `GameItems.Items.csv` 입니다.
- CSV 는 BOM 이 없는 UTF-8 로 씁니다.
- `--version` 없이 실행하면 폴더에 있던 같은 이름의 CSV 를 덮어씁니다.

### `--version` 과 `--force`

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv --version 1.2.0
```

|인자|뜻|
|-|-|
|`--version`|출력 폴더 아래에 만들 폴더 이름. 이 예에서는 `./csv/1.2.0` 에 CSV 를 씁니다|

- `--version` 으로 지정한 폴더에 파일이 이미 있으면 덮어쓰지 않고 실패합니다. 같은 이름으로 다시 추출하려면 `--force` 를 함께 지정합니다.
- `--force` 는 `--version` 을 지정했을 때만 뜻이 있습니다.
- 빌드 파이프라인에서 쓰는 방법은 [추출 결과를 폴더별로 나누기](../../guide-code/05-build-pipeline.md#추출-결과를-폴더별로-나누기) 에서 설명합니다.

### `--start-cell`

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv --start-cell B3
```

|인자|뜻|
|-|-|
|`--start-cell`|헤더가 시작하는 셀. 이 예에서는 모든 시트의 헤더를 셀 B3 부터 읽습니다|

- 생략하면 `A1` 입니다.
- `[StaticDataRecord]` 의 셋째 인자에 셀 주소를 명시한 레코드는 `--start-cell` 과 상관없이 그 셀에서 읽습니다. 두 값이 다르면 추출기가 그 레코드에서 `--start-cell` 이 무시된다는 것을 `Warning` 으로 알립니다. 선언하는 방법은 [시트마다 헤더가 시작하는 셀이 다를 때](../../guide-code/01-record-and-table.md#시트마다-헤더가-시작하는-셀이-다를-때) 에서 설명합니다.
- 헤더 행보다 위에 있는 행은 읽지 않습니다.

## 종료 코드

|종료 코드|뜻|
|-|-|
|`0`|추출에 성공했고 CSV 를 썼습니다. `--help` 로 인자 설명만 본 경우도 `0` 입니다|
|`1`|실패했습니다. 시트나 레코드에 오류가 있거나, 인자가 잘못되었거나, 지정한 경로가 없습니다|

- 오류가 하나라도 있으면 CSV 는 하나도 쓰지 않습니다.
- 출력 폴더에 있던 이전 CSV 는 추출이 실패한 뒤에도 그대로 남습니다.

## 로그

- 로그는 콘솔에 출력합니다. 줄마다 시각과 `[Information]`, `[Warning]`, `[Error]` 같은 레벨이 앞에 붙습니다.
- `--log-path` 로 폴더를 지정하면 같은 내용을 파일로도 남깁니다. 파일은 그 폴더에 날짜별로 하나씩 만들어지고 이름은 `log` 로 시작하는 `.txt` 입니다.
- `--min-log-level` 보다 낮은 레벨의 줄은 콘솔과 파일 어디에도 남지 않습니다.
- 성공하면 마지막 줄에 완료 문구가 나옵니다. 예는 [성공했을 때](../../guide-data/02-extract.md#성공했을-때) 에 있습니다.
- 오류는 어느 Excel 파일의 어느 시트인지로 시작합니다. 읽는 법과 자주 보는 오류는 [오류 읽는 법](../../guide-data/02-extract.md#오류-읽는-법) 에서 설명합니다.
- 추출하는 동안 레코드 폴더나 Excel 폴더의 파일이 추가, 삭제, 수정되면 `Warning` 으로 알립니다.

## 문구의 언어

로그와 `--help` 의 문구는 OS 의 표시 언어를 따릅니다. 한국어, 영어, 일본어, 중국어(간체, 번체)로 나오고 그 밖의 언어에서는 영문으로 나옵니다. 한 언어로 고정하는 방법은 [도구가 내는 문구의 언어](../installation.md#도구가-내는-문구의-언어) 에서 설명합니다.

## 검사하지 않는 것

외래 키처럼 다른 시트의 값과 맞춰 보는 검사는 추출기가 하지 않고 데이터를 로드할 때 합니다. [추출기가 검사하지 않는 것](../../guide-data/02-extract.md#추출기가-검사하지-않는-것) 에서 설명합니다.

## 함께 읽을 것

- [추출해서 데이터 확인](../../guide-data/02-extract.md)
- [빌드 파이프라인 구성 방법](../../guide-code/05-build-pipeline.md)
- [`StaticDataHeaderGenerator`](./StaticDataHeaderGenerator.md)
- [유효성 검사](../validation.md)
- [설치](../installation.md)

---

[목차](../../README.md)

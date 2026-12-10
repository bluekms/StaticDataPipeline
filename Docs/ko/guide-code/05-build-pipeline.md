# 빌드 파이프라인 구성 방법

데이터나 코드가 올라올 때마다 Sdp 의 검사를 자동으로 실행하도록 구성하는 방법을 설명합니다. Sdp 는 빌드 파이프라인을 요구하지 않습니다. 이 문서의 단계는 모두 손으로 실행하는 명령과 같고, 어떤 CI 제품을 쓰든 셸 명령을 실행하는 단계로 옮길 수 있습니다.

## 자동으로 실행할 수 있는 것

Sdp 의 검사는 세 시점으로 나뉩니다. 세 단계를 차례로 실행하면 데이터와 코드의 오류를 배포 전에 모두 확인할 수 있습니다.

```mermaid
flowchart LR
    Push["Excel 이나 레코드 변경"] --> Build["1. 프로젝트 빌드"]
    Build --> Extract["2. CSV 추출"]
    Extract --> Load["3. 로드 검사"]
    Load --> Deploy["CSV 와 어셈블리 배포"]
```

|단계|실행하는 것|여기서 잡는 오류|
|-|-|-|
|1. 프로젝트 빌드|`dotnet build`|레코드, 테이블, TableSet 선언의 결함. 소스 제너레이터가 `SDPxxxx` 오류로 알립니다|
|2. CSV 추출|`ExcelColumnExtractor`|시트에 없는 헤더, 타입에 맞지 않는 셀 값, `[Range]` 같은 조건을 벗어난 값, 중복된 키|
|3. 로드 검사|`LoadAsync` 를 한 번 호출하는 테스트|다른 시트의 값을 가리키는 외래 키처럼 시트를 모두 읽어야 알 수 있는 오류|

세 단계는 모두 실패하면 0 이 아닌 종료 코드를 반환하므로 파이프라인은 실패한 단계에서 멈춥니다.

## 준비할 것

|필요한 것|설명|
|-|-|
|.NET SDK|프로젝트를 빌드하고 테스트를 실행합니다|
|추출기 `ExcelColumnExtractor`|실행 파일 하나입니다. .NET 을 설치하지 않아도 실행됩니다. Windows 용과 Linux 용이 따로 있고 받는 방법은 [설치](../reference/installation.md) 에서 설명합니다|
|레코드 폴더와 Excel 폴더|두 폴더가 다른 저장소에 있다면 둘 다 받아 둡니다|

이 문서의 명령은 [시작하기](../01-getting-started.md) 의 `MyGame` 폴더를 기준으로 적었습니다. 실행 파일 이름은 Windows 기준이고 Linux 에서는 `.exe` 를 뺍니다.

## 1. 프로젝트 빌드

```bash
dotnet build
```

선언에 결함이 있으면 빌드가 `SDP` 로 시작하는 오류로 멈춥니다. Excel 이나 CSV 가 없어도 실행할 수 있는 단계이므로 가장 먼저 둡니다. 각 오류의 뜻은 [진단 코드](../reference/diagnostics.md) 에서 설명합니다.

## 2. CSV 추출

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv
```

|인자|뜻|
|-|-|
|`--record-path`|레코드 `.cs` 파일이 있는 폴더|
|`--excel-path`|Excel 파일이 있는 폴더|
|`--output-path`|CSV 를 쓸 폴더. 없으면 만듭니다|

이 명령은 데이터 작업자가 자기 PC 에서 실행하는 명령과 같습니다. 오류를 읽는 법은 [추출해서 데이터 확인](../guide-data/02-extract.md) 에서 설명합니다.

### 종료 코드

|종료 코드|뜻|
|-|-|
|`0`|추출에 성공했고 CSV 를 썼습니다|
|`1`|실패했습니다. 시트나 레코드에 오류가 있거나, 인자가 잘못되었거나, 지정한 경로가 없습니다|

- **오류가 하나라도 있으면 CSV 는 하나도 쓰지 않습니다.** 일부 시트만 새로 추출된 폴더가 다음 단계로 넘어가는 일이 없습니다.
- 출력 폴더에 있던 이전 CSV 는 추출이 실패한 뒤에도 그대로 남습니다. 종료 코드를 확인하지 않고 다음 단계로 넘어가면 이전 CSV 를 쓰게 되므로, 종료 코드가 0 이 아니면 파이프라인을 멈추도록 구성합니다.

### 추출 결과를 폴더별로 나누기

`--version` 을 지정하면 출력 폴더 아래에 그 이름의 폴더를 만들고 거기에 CSV 를 씁니다. 빌드 번호나 날짜별로 결과를 따로 두고 싶을 때 씁니다.

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv --version 1.2.0
```

|인자|뜻|
|-|-|
|`--version`|출력 폴더 아래에 만들 폴더 이름. 이 예에서는 `./csv/1.2.0` 에 CSV 를 씁니다|
|`--force`|`--version` 으로 지정한 폴더에 파일이 이미 있어도 덮어씁니다|

`--version` 으로 지정한 폴더에 파일이 이미 있으면 추출기는 덮어쓰지 않고 실패합니다. 같은 이름으로 다시 추출해야 하면 `--force` 를 함께 지정합니다.

### 로그

추출기는 로그를 콘솔에 출력합니다. `--log-path` 로 폴더를 지정하면 파일로도 남깁니다.

로그의 문구는 파이프라인을 실행하는 OS 의 표시 언어를 따릅니다. 로그를 한 언어로 고정하는 방법은 [설치](../reference/installation.md#도구가-내는-문구의-언어) 에서 설명합니다.

## 3. 로드 검사

외래 키처럼 다른 시트의 값과 맞춰 보는 검사는 추출기가 하지 않고 데이터를 로드할 때 합니다. 추출한 CSV 를 한 번 로드해 보는 테스트를 두면 이 검사도 배포 전에 실행할 수 있습니다.

```csharp
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class StaticDataLoadTests
{
    [Fact]
    public async Task ExtractedCsv_Loads()
    {
        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);

        await staticData.LoadAsync("./csv");
    }
}
```

```bash
dotnet test
```

- `LoadAsync` 는 TableSet 의 모든 테이블을 로드하고 검증합니다. 오류가 있으면 예외를 던지므로 테스트가 실패합니다.
- `"./csv"` 는 테스트를 실행하는 위치에 맞춰 2단계의 출력 폴더를 가리키도록 고칩니다.
- 테스트 프로젝트가 따로 없다면 프로그램의 시작 코드에서 `LoadAsync` 를 호출하는 것으로도 같은 검사를 할 수 있습니다. 다만 이때는 배포한 뒤에 오류를 알게 됩니다.

오류는 추출기의 오류와 같은 모양으로 어느 시트의 어느 값인지 알려 줍니다.

```
'GameItems' Excel 파일의 'Quests' 시트: 'QuestRecord.RewardItemId'의 '9' 값이 'ItemTable.Id'에 없습니다.
```

외래 키를 선언하는 방법은 [테이블 사이의 참조 검증](./02-foreign-keys.md) 에서, 로드할 때 하는 검사와 예외는 [로드 및 조회](./03-load.md) 에서 설명합니다.

## 추출한 CSV 를 두는 곳

추출한 CSV 를 어디에 둘지는 Sdp 가 정하지 않습니다. 프로그램이 `LoadAsync` 에 넘기는 폴더에서 CSV 를 읽을 수 있으면 됩니다. 흔히 다음 가운데 하나를 고릅니다.

- 빌드한 어셈블리와 함께 배포합니다.
- 저장소에 올려 코드와 함께 버전을 관리합니다.
- 저장소 밖의 보관소에 버전별로 올리고 프로그램이 시작할 때 받습니다.

유니티 프로젝트에서 CSV 를 두는 곳은 [유니티에서 사용](./06-unity.md) 에서 설명합니다.

## 선택: 표준 헤더 파일 갱신

스키마가 복잡한 레코드가 있는 팀은 표준 헤더 파일을 파이프라인에서 다시 만들 수도 있습니다. 레코드가 바뀔 때마다 아래 명령을 실행해 결과를 늘 같은 자리에 두면, 시트를 고치는 사람이 생성기를 직접 실행하지 않아도 최신 헤더를 찾을 수 있습니다.

```bash
./StaticDataHeaderGenerator.exe all-header --record-path ./Records --output-file ./Headers/AllHeaders.md
```

|인자|뜻|
|-|-|
|`all-header`|`[StaticDataRecord]` 를 붙인 모든 레코드의 헤더를 만드는 명령|
|`--record-path`|레코드 `.cs` 파일이 있는 폴더|
|`--output-file`|헤더를 쓸 Markdown 파일. 폴더가 없으면 만듭니다|

생성기도 성공하면 `0`, 실패하면 `1` 을 반환합니다. 이 단계는 필요한 팀만 둡니다. 헤더를 손으로 적는 팀이나 생성기를 각자 실행하는 팀에는 필요하지 않습니다. 표준 헤더의 규칙과 쓰는 법은 [표준 헤더 생성과 사용](../guide-common/standard-header.md) 에서 설명합니다.

## 다음에 읽을 것

- 추출기와 표준 헤더 생성기의 모든 옵션은 [`ExcelColumnExtractor`](../reference/tools/ExcelColumnExtractor.md) 와 [`StaticDataHeaderGenerator`](../reference/tools/StaticDataHeaderGenerator.md) 에서 설명합니다.
- 빌드, 추출, 로드에서 하는 검사의 전체 목록은 [유효성 검사](../reference/validation.md) 에서 설명합니다.
- 유니티 프로젝트의 구성은 [유니티에서 사용](./06-unity.md) 에서 설명합니다.

---

[목차](../README.md)

# 설치

이 문서는 [Releases 페이지](https://github.com/bluekms/StaticDataPipeline/releases) 에서 받는 파일과 설치하는 방법을 설명합니다. 처음이라면 [시작하기의 1단계](../01-getting-started.md#1-설치) 를 먼저 따라 해 보세요.

## 단계별로 필요한 것

[Sdp 동작 흐름](../02-introduction.md#sdp-동작-흐름) 의 단계마다 설치할 것이 다릅니다. 자기 단계에 해당하는 줄만 준비하면 됩니다.

|단계|필요한 것|
|-|-|
|**데이터 작업자**|<ul><li>Excel</li><li>데이터를 올리기 전에 직접 검증하려면 `ExcelColumnExtractor` 실행 파일</li><li>표준 헤더를 만들려면 `StaticDataHeaderGenerator` 실행 파일</li></ul>|
|**코드 작업자**|<ul><li>.NET 10 SDK</li><li>`Sdp.dll` 참조</li><li>`Sdp.SourceGenerator.dll` 분석기 참조</li><li>표준 헤더를 만들려면 `StaticDataHeaderGenerator` 실행 파일</li></ul>|
|**빌드 파이프라인**|<ul><li>`ExcelColumnExtractor` 실행 파일</li><li>프로젝트를 빌드할 .NET SDK</li></ul>|
|**런타임**|<ul><li>`Sdp.dll`</li><li>빌드한 프로젝트의 어셈블리</li><li>추출한 CSV 폴더</li></ul>|

## Releases 에서 받는 파일

|파일|용도|
|-|-|
|`Sdp-v<버전>.zip`|라이브러리입니다. 아래 세 폴더가 들어 있고 필요한 폴더만 골라 씁니다|
|`Sdp.Tools-v<버전>-win-x64.zip`|Windows 용 도구입니다. `ExcelColumnExtractor.exe` 와 `StaticDataHeaderGenerator.exe` 가 들어 있습니다|
|`Sdp.Tools-v<버전>-linux-x64.zip`|Linux 용 도구입니다. `ExcelColumnExtractor` 와 `StaticDataHeaderGenerator` 가 들어 있습니다|

`Sdp-v<버전>.zip` 의 폴더는 다음과 같습니다.

|폴더|용도|
|-|-|
|`net10.0`|서버와 도구 프로젝트에서 참조합니다. `Sdp.dll` 과 언어 리소스가 든 `ko`, `ja`, `zh-Hans`, `zh-Hant` 폴더가 들어 있습니다|
|`netstandard2.1`|유니티에서 참조합니다. `Sdp.dll` 만 들어 있습니다|
|`analyzers`|소스 제너레이터 `Sdp.SourceGenerator.dll` 이 들어 있습니다. 서버와 유니티가 같은 파일을 씁니다|

NuGet 패키지는 아직 배포하지 않습니다.

## 도구 설치

도구 zip 을 풀면 실행 파일 둘이 나옵니다. 두 도구는 각각 실행 파일 하나로 되어 있습니다. .NET 런타임을 설치하지 않아도 실행되고, 함께 두어야 하는 파일도 없습니다. 원하는 폴더에 두거나 PATH 에 추가하면 됩니다.

도구는 처음 실행할 때 실행 파일에 든 런타임을 임시 폴더에 풀어 두고 다음부터는 그것을 씁니다. 임시 폴더는 Windows 에서 `%TEMP%\.net`, Linux 에서 `$HOME/.net` 입니다. 그 폴더에 쓸 수 없는 환경이면 `DOTNET_BUNDLE_EXTRACT_BASE_DIR` 환경 변수로 다른 폴더를 지정합니다.

Linux 에서는 시스템에 ICU 라이브러리(libicu)가 있어야 합니다. 대부분의 배포판에는 들어 있지만 도커의 최소 이미지에는 없을 수 있습니다. 없으면 도구가 `Couldn't find a valid ICU package installed on the system.` 이라는 문구를 내고 멈춥니다. 이때는 배포판의 패키지 관리자로 설치합니다.

```bash
apt-get install -y libicu74
```

패키지 이름의 숫자는 배포판 버전마다 다릅니다. Ubuntu 24.04 는 `libicu74`, Debian 12 는 `libicu72` 입니다.

### 도구가 내는 문구의 언어

두 도구는 OS 의 표시 언어에 맞춰 문구를 냅니다. 언어 리소스가 실행 파일에 들어 있어 따로 받을 것이 없습니다.

|OS 의 표시 언어|문구|
|-|-|
|한국어|한글|
|영어|영문|
|일본어|일문|
|중국어 간체|중문 간체|
|중국어 번체|중문 번체|
|그 밖의 언어|영문|

한글이 기준입니다. 영문, 일문, 중문 문구는 AI 가 옮긴 것이라 어색한 곳이 있을 수 있습니다. 양해를 부탁드립니다.

`--help` 가 보여 주는 옵션 설명도 표시 언어를 따릅니다. `--help` 의 첫 두 줄(도구 이름과 버전, Copyright)과 기본값 표시 `(Default: ...)` 만 언어와 상관없이 영문입니다.

Linux 에서는 `LANG` 환경 변수를 따릅니다. `LANG=ko_KR.UTF-8` 이면 한글, `LANG=en_US.UTF-8` 이면 영문, `LANG=ja_JP.UTF-8` 이면 일문, `LANG=zh_CN.UTF-8` 이면 중문입니다. `LC_ALL` 이나 `LC_MESSAGES` 를 설정했다면 그 값을 `LANG` 보다 먼저 따릅니다.

Windows 에서 OS 언어와 상관없이 영문으로 고정하려면 `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` 환경 변수를 설정합니다. CI 로그를 영문으로 고정할 때 씁니다. 이 변수는 문구만이 아니라 도구 프로세스의 문화권 전체를 고정합니다.

## Sdp 참조

`Sdp-v<버전>.zip` 을 프로젝트의 `libs` 폴더에 풀었다면 프로젝트 파일에 다음을 추가합니다.

```xml
<ItemGroup>
  <Reference Include="Sdp">
    <HintPath>libs\net10.0\Sdp.dll</HintPath>
  </Reference>
  <Analyzer Include="libs\analyzers\Sdp.SourceGenerator.dll" />
  <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="9.0.7" />
</ItemGroup>
```

- `Sdp.SourceGenerator.dll` 은 프로젝트를 빌드할 때 CSV 매핑, 테이블 로드, 외래 키 검증, 뷰 생성 코드를 생성합니다. 레코드, 테이블, `StaticDataManager` 를 선언하는 프로젝트는 이 dll 을 **분석기로** 참조해야 합니다.
- `<Reference HintPath>` 로 참조하면 `Sdp.dll` 이 의존하는 패키지가 함께 참조되지 않습니다. 그래서 `Microsoft.Extensions.Logging.Abstractions` (9.0.7) 를 직접 추가합니다. `netstandard2.1` 폴더의 `Sdp.dll` 은 유니티에 맞춰 `Microsoft.Extensions.Logging.Abstractions` 8.0.0 과 `System.Collections.Immutable` 8.0.0 으로 빌드되어 있습니다. 이 dll 을 쓸 때는 `System.Collections.Immutable` (8.0.0 이상) 도 추가합니다.

### Sdp 가 내는 오류 문구의 언어

Sdp 가 로드할 때 내는 오류 문구에도 한글, 영문, 일문, 중문 간체, 중문 번체가 있습니다. `net10.0` 폴더를 푼 그대로 두어 `Sdp.dll` 옆에 `ko`, `ja`, `zh-Hans`, `zh-Hant` 폴더가 있게 하고 참조하면 OS 의 표시 언어에 맞는 문구가 나옵니다. `Sdp.dll` 만 참조하면 항상 영문입니다.

유니티에서는 문구가 영문으로 나옵니다. 유니티는 언어 폴더의 리소스 dll 을 빌드에 포함하지 않는 경우가 있어 `netstandard2.1` 폴더에는 `ko`, `ja`, `zh-Hans`, `zh-Hant` 폴더를 하나도 넣지 않았습니다.

유니티에 넣는 방법, 그리고 Unity 2021 LTS 처럼 Sdp 의 소스 제너레이터를 실행할 수 없는 환경에서 쓰는 방법은 [유니티에서 사용](../guide-code/06-unity.md) 에서 설명합니다. 생성되는 코드의 종류와 확인하는 방법은 [소스 제너레이터](./source-generator.md) 에서 설명합니다.

---

[목차](../README.md)

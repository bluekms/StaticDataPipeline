# 2. 설치

## 요구 환경

- **.NET SDK** 필요 — 정확한 버전은 리포지토리의 `global.json` 에 명시되어 있습니다

</br></br></br>

## 자리별로 필요한 것

Sdp 가 쓰이는 네 자리 ([1. 소개](./01-introduction.md#네-자리에서-쓰인다)) 마다 설치할 것이 다릅니다. 자기 자리에 해당하는 줄만 준비하면 됩니다.

|자리|필요한 것|필요 없는 것|
|-|-|-|
|**데이터 작업자**|Excel. 표준 헤더는 빌드가 만든 Markdown 을 받아 쓴다. 푸시 전에 직접 검증하고 싶다면 `ExcelColumnExtractor` 실행 파일 (.NET 설치 불필요)|`Sdp.dll`, 소스 제너레이터, .NET SDK|
|**레코드 작업자**|.NET SDK, `Sdp.dll` 참조, `Sdp.SourceGenerator` 분석기 참조 (아래 3)|CLI 두 도구 (로컬에서 추출을 확인하고 싶을 때만)|
|**빌드**|CLI 두 실행 파일, 소비자 프로젝트를 빌드할 .NET SDK|Excel 설치 (추출기는 Excel 없이 `.xlsx` 를 읽는다)|
|**런타임**|`Sdp.dll`, 빌드된 소비자 어셈블리, 추출된 CSV 폴더|CLI 두 도구, 소스 제너레이터, Excel, 레코드 소스|

</br></br></br>

## 설치 방법

### 1. GitHub Releases에서 받기

[Releases 페이지](https://github.com/bluekms/StaticDataPipeline/releases) 에서 내려받습니다. CLI 두 도구는 단일 실행 파일이라 원하는 경로에 배치하거나 PATH 에 추가하면 됩니다.

|파일|용도|
|-|-|
|`ExcelColumnExtractor-v<버전>-win-x64.exe` / `-linux-x64`|Excel → CSV 추출 CLI|
|`StaticDataHeaderGenerator-v<버전>-win-x64.exe` / `-linux-x64`|표준 헤더 생성 CLI|
|`Sdp-v<버전>-net10.0.zip`|런타임 라이브러리 (net10.0 빌드). `Sdp.dll` 과 한글 문구가 든 `ko` 폴더 — 서버와 도구 프로젝트에서 참조|
|`Sdp-v<버전>-netstandard2.1.zip`|런타임 라이브러리 (netstandard2.1 빌드). `Sdp.dll` 만 — 유니티에서 참조|

CLI 두 도구는 `--self-contained` 단일 실행 파일이라 .NET 런타임 설치가 따로 필요하지 않습니다. 함께 둘 파일도 없습니다. 실행 파일 하나만 다른 폴더나 다른 PC 로 옮겨도 그대로 동작합니다. 처음 실행할 때 실행 파일에 든 런타임을 임시 폴더(Windows 는 `%TEMP%\.net`, Linux 는 `$HOME/.net`)에 한 번 풀어 두고 다음부터는 그것을 씁니다. 그 폴더에 쓸 수 없는 환경이면 `DOTNET_BUNDLE_EXTRACT_BASE_DIR` 환경 변수로 다른 폴더를 지정합니다.

두 도구가 내는 문구의 언어는 OS 의 표시 언어를 따릅니다. 언어 리소스가 실행 파일 안에 들어 있어 따로 받을 것이 없습니다. 단, `--help` 의 첫 두 줄(도구 이름과 버전, Copyright)과 기본값 표시 `(Default: ...)` 는 언어와 상관없이 영문입니다.

| OS 의 표시 언어 | 문구 |
|---|---|
| 한국어 | 한글 |
| 일본어 | 일문 |
| 중국어 간체 | 중문 간체 |
| 그 밖의 언어 (중국어 번체 포함) | 영문 |

일문과 중문 문구는 AI 가 옮긴 것이라 어색한 곳이 있을 수 있습니다. 양해를 부탁드립니다. 영문과 한글이 기준입니다.

Linux 에서는 `LANG` 환경 변수를 따릅니다. `LANG=ko_KR.UTF-8` 이면 한글, `LANG=ja_JP.UTF-8` 이면 일문, `LANG=zh_CN.UTF-8` 이면 중문, `LANG=en_US.UTF-8` 이면 영문이 나옵니다. `LC_ALL` 이나 `LC_MESSAGES` 가 설정되어 있으면 그 값이 `LANG` 보다 먼저입니다. Windows 에서 OS 언어와 상관없이 영문으로 고정하려면 `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` 환경 변수를 둡니다. CI 로그를 영문으로 고정하고 싶을 때 씁니다. 이 변수는 문구만이 아니라 도구 프로세스의 문화권 전체를 고정합니다.

`Sdp.dll` 은 현재 프로젝트에서 직접 참조해야 합니다 (NuGet 패키지 배포는 추후 지원 예정). 아래 3 의 소스 제너레이터도 함께 참조합니다. `Sdp.SourceGenerator.dll` 은 Releases 에 올라가지 않으므로 아래 2 의 소스 빌드 결과물 `Sdp.SourceGenerator/bin/Release/netstandard2.0/Sdp.SourceGenerator.dll` 에서 가져옵니다.

Sdp 가 로드할 때 내는 오류 문구는 영문과 한글이 있습니다. net10.0 zip 은 압축을 푼 모양 그대로 `Sdp.dll` 옆에 `ko` 폴더를 두고 참조하면 OS 의 표시 언어가 한국어일 때 한글로 나옵니다. `Sdp.dll` 만 참조하면 항상 영문입니다. 유니티에서는 netstandard2.1 zip 의 `Sdp.dll` 만 넣습니다. 유니티는 `ko` 폴더의 리소스 dll 을 빌드에 싣지 않는 경우가 있어 문구는 영문으로 나옵니다.

### 2. 소스 빌드

```bash
git clone https://github.com/bluekms/StaticDataPipeline.git
cd StaticDataPipeline
dotnet build -c Release
```

Releases 에 올라가는 것과 같은 단일 실행 파일은 대상 플랫폼을 주어 게시하면 나옵니다. 단일 파일, self-contained 설정은 두 도구의 프로젝트 파일에 들어 있습니다.

```bash
dotnet publish ./ExcelColumnExtractor -c Release -r win-x64 -o ./artifacts/ExcelColumnExtractor
dotnet publish ./StaticDataHeaderGenerator -c Release -r linux-x64 -o ./artifacts/StaticDataHeaderGenerator
```

출력 폴더에는 `.pdb`, `.xml` 같은 파일도 함께 생기지만 실행에 필요한 것은 실행 파일 하나입니다.

### 3. 소스 제너레이터 참조

CSV 매핑, 테이블 로드, 외래 키 검증, 뷰 빌드 코드는 `Sdp.SourceGenerator` 가 컴파일 시점에 생성합니다. 레코드, 테이블, 매니저를 선언하는 프로젝트는 `Sdp` 와 함께 `Sdp.SourceGenerator` 를 **분석기로** 참조해야 합니다.

소스 빌드로 가져온 경우:

```xml
<ItemGroup>
  <ProjectReference Include="..\StaticDataPipeline\Sdp\Sdp.csproj" />
  <ProjectReference Include="..\StaticDataPipeline\Sdp.SourceGenerator\Sdp.SourceGenerator.csproj"
                    OutputItemType="Analyzer"
                    ReferenceOutputAssembly="false" />
</ItemGroup>
```

dll 로 받은 경우 (`Sdp.dll` 과 `ko` 폴더는 Releases 의 net10.0 zip 을 풀어서, `Sdp.SourceGenerator.dll` 은 소스 빌드의 `Sdp.SourceGenerator/bin/Release/netstandard2.0/` 에서 `libs` 로 복사했다고 가정):

```xml
<ItemGroup>
  <Reference Include="Sdp">
    <HintPath>libs\Sdp.dll</HintPath>
  </Reference>
  <Analyzer Include="libs\Sdp.SourceGenerator.dll" />
  <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="9.0.7" />
</ItemGroup>
```

`<Reference HintPath>` 는 `Sdp.dll` 이 의존하는 패키지를 전이시키지 않으므로 `Microsoft.Extensions.Logging.Abstractions` (9.0.7) 를 소비 프로젝트에 직접 추가합니다. netstandard2.1 빌드의 `Sdp.dll` 을 쓰는 경우에는 `System.Collections.Immutable` (9.0.7) 도 함께 추가합니다.

무엇이 생성되는지, 생성 코드를 확인하는 법, Unity 2021 LTS 처럼 소스 제너레이터를 실행할 수 없는 환경에서 쓰는 법은 [5.5 소스 제너레이터](./05-advanced/05-source-generator.md) 에 있습니다.

---

[← 이전: 1. 소개](./01-introduction.md) | [목차](./README.md) | [다음: 3.1 Excel 작업하기 →](./03-usage/01-record-to-excel.md)

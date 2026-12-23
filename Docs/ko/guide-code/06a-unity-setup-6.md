# Unity 6.0 이상에 Sdp 넣기

Unity 6.0 이상의 유니티 프로젝트에 `Sdp.dll` 과 소스 제너레이터를 넣는 방법을 설명합니다. [유니티에서 사용](./06-unity.md) 의 1번과 2번에 해당합니다. Unity 6.0 미만이라면 [Unity 6.0 미만에 Sdp 넣기](./06b-unity-setup-before-6.md) 를 따릅니다.

## 1. Sdp.dll 넣기

[Releases 페이지](https://github.com/bluekms/StaticDataPipeline/releases) 에서 받은 `Sdp-v<버전>.zip` 의 `netstandard2.1` 폴더에 있는 `Sdp.dll` 을 `Assets` 아래의 폴더에 둡니다. 이 문서는 `Assets/Sdp/Plugins` 에 두었습니다. `net10.0` 폴더의 `Sdp.dll` 은 유니티에서 쓰지 않습니다.

유니티에서는 Sdp 의 오류 문구가 영문으로 나옵니다. `netstandard2.1` 폴더에는 언어 리소스가 들어 있지 않습니다.

### 의존 dll 넣기

`Sdp.dll` 은 `Microsoft.Extensions.Logging.Abstractions` 와 `System.Collections.Immutable` 두 패키지를 씁니다. 아래 dll 네 개를 넣습니다.

의존 dll 은 NuGet 패키지로 배포됩니다. 두 패키지를 참조하는 프로젝트를 하나 만들어 빌드하면 두 패키지가 의존하는 dll 까지 함께 받습니다. .NET SDK 가 필요합니다.

1. 유니티 프로젝트의 `Assets` 밖에 폴더를 하나 만들고 다음 내용의 `SdpDependencies.csproj` 를 둡니다.

   ```xml
   <Project Sdk="Microsoft.NET.Sdk">

     <PropertyGroup>
       <TargetFramework>netstandard2.1</TargetFramework>
       <CopyLocalLockFileAssemblies>true</CopyLocalLockFileAssemblies>
       <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
     </PropertyGroup>

     <ItemGroup>
       <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="8.0.0" />
       <PackageReference Include="System.Collections.Immutable" Version="8.0.0" />
     </ItemGroup>

   </Project>
   ```

2. 그 폴더에서 다음 명령을 실행합니다.

   ```bash
   dotnet build SdpDependencies.csproj -c Release -o out
   ```

3. `out` 폴더의 dll 가운데 아래 폴더 그림에 있는 네 개를 `Sdp.dll` 과 같은 폴더에 둡니다. 나머지는 넣지 않습니다. `System.Memory.dll` 같은 dll 은 유니티에 이미 들어 있습니다.

넣고 나면 폴더는 다음과 같습니다.

```
Assets/Sdp/Plugins/
├── Sdp.dll
├── Microsoft.Extensions.Logging.Abstractions.dll
├── Microsoft.Extensions.DependencyInjection.Abstractions.dll
├── System.Collections.Immutable.dll
└── System.Runtime.CompilerServices.Unsafe.dll
```

- 프로젝트 파일에 적은 버전은 `Sdp.dll` 이 참조하는 버전입니다. Sdp 를 새 버전으로 바꿀 때만 다시 확인합니다.
- 유니티 프로젝트에 같은 이름의 dll 이 이미 있다면 버전이 높은 쪽 하나만 남깁니다. `System.Collections.Immutable` 은 8.0.0 이상이어야 합니다.
- 이 dll 들이 이미 들어 있는 유니티 에디터 버전도 있습니다. Unity 6.3 에는 없고 Unity 6.6 에는 있습니다. 에디터에 dll 이 들어 있는 버전에서는 넣든 넣지 않든 컴파일됩니다.
- Unity 6.3 에서 dll 을 넣지 않으면 `Microsoft.Extensions.Logging` 네임스페이스를 찾지 못한다는 컴파일 오류가 납니다.

## 2. 소스 제너레이터를 분석기로 넣기

`Sdp-v<버전>.zip` 의 `analyzers` 폴더에 있는 `Sdp.SourceGenerator.dll` 을 유니티가 분석기로 인식하게 합니다.

1. `Sdp.SourceGenerator.dll` 을 `Assets` 아래의 폴더에 둡니다.
2. 유니티 에디터에서 이 dll 을 선택하고 Inspector 의 플랫폼 선택을 모두 해제합니다. 빌드한 게임에는 들어가지 않아야 하기 때문입니다. 해제하지 않으면 유니티가 이 dll 을 게임 코드로 읽으려다 `Unable to resolve reference 'Microsoft.CodeAnalysis'` 오류를 냅니다.
3. 같은 Inspector 의 Asset Labels 에 `RoslynAnalyzer` 라벨을 추가합니다.

이렇게 두면 유니티가 스크립트를 컴파일할 때마다 코드가 생성됩니다. 레코드, 테이블, `GameStaticData` 는 이 dll 과 같은 어셈블리 정의 범위에 두어야 합니다. 선언이 잘못되었으면 유니티 콘솔에 `SDP` 로 시작하는 오류가 나옵니다. 각 오류의 뜻은 [진단 코드](../reference/diagnostics.md) 에서 설명합니다.

## 다음에 할 일

[유니티에서 사용](./06-unity.md#3-c-9-에-맞춰-선언하기) 으로 돌아가 3번부터 이어서 합니다.

# Unity 6.0 미만에 Sdp 넣기

Unity 6.0 미만의 유니티 프로젝트에 `Sdp.dll` 을 넣고 유니티 밖에서 코드를 생성하는 방법을 설명합니다. [유니티에서 사용](./06-unity.md) 의 1번과 2번에 해당합니다. Unity 6.0 이상이라면 [Unity 6.0 이상에 Sdp 넣기](./06a-unity-setup-6.md) 를 따릅니다.

## 1. Sdp.dll 넣기

[Releases 페이지](https://github.com/bluekms/StaticDataPipeline/releases) 에서 받은 `Sdp-v<버전>.zip` 의 `netstandard2.1` 폴더에 있는 `Sdp.dll` 을 `Assets` 아래의 폴더에 둡니다. 이 문서는 `Assets/Sdp/Plugins` 에 두었습니다. `net10.0` 폴더의 `Sdp.dll` 은 유니티에서 쓰지 않습니다.

유니티에서는 Sdp 의 오류 문구가 영문으로 나옵니다. `netstandard2.1` 폴더에는 언어 리소스가 들어 있지 않습니다.

### 의존 dll 넣기

`Sdp.dll` 은 `Microsoft.Extensions.Logging.Abstractions` 와 `System.Collections.Immutable` 두 패키지를 씁니다. Unity 6.0 미만에서는 아래 dll 네 개를 넣습니다.

의존 dll 은 NuGet 패키지로 배포됩니다. 두 패키지를 참조하는 프로젝트를 하나 만들어 빌드하면 두 패키지가 의존하는 dll 까지 함께 받습니다. .NET SDK 가 필요하고 2번에서 코드를 생성할 때도 같은 SDK 를 씁니다.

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

## 2. 유니티 밖에서 코드 생성하기

유니티 밖에 .NET 프로젝트를 하나 두고 거기서 코드를 생성해 유니티 프로젝트에 복사합니다.

![유니티 밖에서 코드를 생성하는 흐름. Assets/Sdp/StaticData 의 레코드, 테이블, GameStaticData 를 Generator 프로젝트가 소스 링크로 가져와 dotnet build 로 빌드하고 생성된 .g.cs 를 Assets/Sdp/Generated 로 복사합니다.](./images/unity-generate-flow.svg)

### 생성용 프로젝트

유니티 프로젝트의 `Assets` 밖에 `Generator` 폴더를 만들고 `Generator.csproj` 를 둡니다. 그 안의 `libs` 폴더에는 `netstandard2.1` 폴더의 `Sdp.dll` 과 `analyzers` 폴더의 `Sdp.SourceGenerator.dll` 을 둡니다.

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>disable</ImplicitUsings>
    <EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
  </PropertyGroup>

  <ItemGroup>
    <Compile Include="..\Assets\Sdp\StaticData\**\*.cs" />
  </ItemGroup>

  <ItemGroup>
    <Reference Include="Sdp">
      <HintPath>libs\Sdp.dll</HintPath>
    </Reference>
    <Analyzer Include="libs\Sdp.SourceGenerator.dll" />
    <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="8.0.0" />
  </ItemGroup>

</Project>
```

- `<Compile Include>` 로 유니티 쪽 소스를 그대로 읽습니다. 선언은 유니티 프로젝트 한 곳에만 둡니다.
- `<LangVersion>9.0</LangVersion>` 은 유니티처럼 C# 9 로 컴파일하게 합니다. 여기서 빌드되면 유니티에서도 컴파일됩니다.
- `<EmitCompilerGeneratedFiles>` 는 생성된 코드를 파일로 내보내게 합니다.
- 이 프로젝트는 `UnityEngine` 을 참조하지 않습니다. `Assets/Sdp/StaticData` 의 파일에서 `UnityEngine` 의 타입을 쓰면 여기서 빌드되지 않습니다.

### 코드 생성과 복사

```bash
dotnet build Generator.csproj -c Release --no-incremental
```

생성된 파일은 `obj/Release/net10.0/generated/Sdp.SourceGenerator/Sdp.SourceGenerator.SdpIncrementalGenerator/` 에 만들어집니다. 이 폴더의 `.cs` 파일을 모두 `Assets/Sdp/Generated` 에 복사합니다.

- 빌드하기 전에 위의 `generated` 폴더를 지웁니다. 레코드를 지워도 그 레코드의 파일이 이 폴더에 남아 있을 수 있습니다.
- 복사하기 전에 `Assets/Sdp/Generated` 의 기존 `.cs` 파일을 지웁니다. 지운 레코드의 코드가 남아 있으면 유니티에서 컴파일 오류가 납니다.
- 레코드, 테이블, `GameStaticData` 를 고칠 때마다 다시 생성해야 합니다. 지우기, 빌드, 복사를 스크립트 하나로 묶어 둡니다.

## 다음에 할 일

[유니티에서 사용](./06-unity.md#3-c-9-에-맞춰-선언하기) 으로 돌아가 3번부터 이어서 합니다.

# 유니티에서 사용

유니티 프로젝트에 Sdp 를 넣고 CSV 를 로드하는 방법을 설명합니다. 레코드, 테이블, `GameStaticData` 를 선언하는 방법은 서버와 같으므로 [시작하기](../01-getting-started.md) 를 먼저 끝낸 뒤 읽기를 권합니다.

Sdp 는 프로젝트를 빌드할 때 소스 제너레이터가 생성한 코드로 CSV 를 읽습니다. 실행 중에 리플렉션으로 타입을 조사하지 않으므로 IL2CPP 빌드와 코드 스트리핑에서도 그대로 동작합니다. `link.xml` 은 필요하지 않습니다.

다음 유니티 버전에서 로드와 조회가 되는 것을 확인했습니다.

|유니티|확인한 구성|
|-|-|
|Unity 2021.3|IL2CPP, Managed Stripping Level High 빌드|
|Unity 6000.6|에디터와 Mono 빌드|

## 유니티 버전에 따라 넣는 방법이 다릅니다

소스 제너레이터 `Sdp.SourceGenerator.dll` 은 Roslyn 4.3 이상의 컴파일러에서 실행됩니다. 유니티가 쓰는 컴파일러가 이보다 오래되었으면 유니티 안에서 실행할 수 없습니다.

|유니티의 컴파일러|넣는 방법|
|-|-|
|Roslyn 4.3 이상|소스 제너레이터를 유니티에 분석기로 넣습니다. 유니티가 스크립트를 컴파일할 때 코드가 생성됩니다|
|그보다 오래된 버전. Unity 2021 LTS 가 여기에 해당합니다|유니티 밖의 .NET 프로젝트에서 코드를 생성해 유니티 프로젝트에 복사합니다|

어느 쪽이든 `Sdp.dll` 을 넣는 방법과 CSV 를 로드하는 방법은 같습니다.

## Sdp.dll 넣기

[Releases 페이지](https://github.com/bluekms/StaticDataPipeline/releases) 에서 받은 `Sdp-v<버전>.zip` 의 `netstandard2.1` 폴더에 있는 `Sdp.dll` 을 `Assets` 아래의 폴더에 둡니다. `net10.0` 폴더의 `Sdp.dll` 은 유니티에서 쓰지 않습니다.

`Sdp.dll` 은 다음 두 패키지를 씁니다. 유니티 버전에 따라 이 두 패키지의 dll 을 직접 넣어야 할 수도 있습니다.

|패키지|버전|
|-|-|
|`Microsoft.Extensions.Logging.Abstractions`|8.0.0|
|`System.Collections.Immutable`|8.0.0|

|유니티|넣는 dll|
|-|-|
|Unity 6000.6|`Sdp.dll` 하나. 두 패키지의 8.0 버전이 유니티 에디터에 들어 있습니다|
|Unity 2021.3|`Sdp.dll` 과 두 패키지의 dll, 그리고 그 dll 이 의존하는 dll. zip 에는 들어 있지 않으므로 NuGet 패키지에서 꺼냅니다|

Unity 2021.3 에서 확인한 프로젝트에는 다음이 들어 있습니다.

```
Assets/Sdp/Plugins/
├── Sdp.dll
├── Microsoft.Extensions.Logging.Abstractions.dll
├── Microsoft.Extensions.DependencyInjection.Abstractions.dll
├── System.Collections.Immutable.dll
├── System.Runtime.CompilerServices.Unsafe.dll
├── System.Memory.dll
├── System.Buffers.dll
└── System.Numerics.Vectors.dll
```

- 유니티에서는 Sdp 의 오류 문구가 영문으로 나옵니다. `netstandard2.1` 폴더에는 언어 리소스가 들어 있지 않습니다.
- 유니티 프로젝트에 같은 dll 이 이미 있다면 하나만 남깁니다.

## 소스 제너레이터를 분석기로 넣기

유니티의 컴파일러가 Roslyn 4.3 이상일 때의 방법입니다. `Sdp-v<버전>.zip` 의 `analyzers` 폴더에 있는 `Sdp.SourceGenerator.dll` 을 유니티가 분석기로 인식하게 합니다.

1. `Sdp.SourceGenerator.dll` 을 `Assets` 아래의 폴더에 둡니다.
2. 유니티 에디터에서 이 dll 을 선택하고 Inspector 의 플랫폼 선택을 모두 해제합니다. 빌드한 게임에는 들어가지 않아야 하기 때문입니다. 해제하지 않으면 유니티가 이 dll 을 게임 코드로 읽으려다 `Unable to resolve reference 'Microsoft.CodeAnalysis'` 오류를 냅니다.
3. 같은 Inspector 의 Asset Labels 에 `RoslynAnalyzer` 라벨을 추가합니다.

이렇게 두면 유니티가 스크립트를 컴파일할 때마다 코드가 생성됩니다. 레코드, 테이블, `GameStaticData` 는 이 dll 과 같은 어셈블리 정의 범위에 두어야 합니다. 선언이 잘못되었으면 유니티 콘솔에 `SDP` 로 시작하는 오류가 나옵니다. 각 오류의 뜻은 [진단 코드](../reference/diagnostics.md) 에서 설명합니다.

쓰고 있는 유니티 버전의 컴파일러와 분석기 설정은 유니티 매뉴얼의 Roslyn analyzers and source generators 항목에서 확인합니다.

Unity 6000.6 에서 이 절차로 코드가 생성되고 `SDP` 오류가 콘솔에 나오는 것을 확인했습니다.

## Unity 2021 LTS 에서 사용

Unity 2021.3 의 컴파일러에서는 Sdp 의 소스 제너레이터를 실행할 수 없습니다. 그래서 유니티 밖에 .NET 프로젝트를 하나 두고 거기서 코드를 생성해 유니티 프로젝트에 복사합니다.

```mermaid
flowchart LR
    Source["Assets/Sdp/StaticData<br>레코드, 테이블, GameStaticData"] -->|소스 링크| Generator["Generator 프로젝트<br>dotnet build"]
    Generator -->|생성된 .g.cs 복사| Generated["Assets/Sdp/Generated"]
```

### 생성용 프로젝트

유니티 프로젝트의 `Assets` 밖에 `Generator` 폴더를 만들고 `Generator.csproj` 를 둡니다. `libs` 폴더에는 `netstandard2.1` 의 `Sdp.dll` 과 `Sdp.SourceGenerator.dll` 을 둡니다.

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
- `<LangVersion>9.0</LangVersion>` 은 Unity 2021.3 처럼 C# 9 로 컴파일하게 합니다. 여기서 빌드되면 유니티에서도 컴파일됩니다.
- `<EmitCompilerGeneratedFiles>` 는 생성된 코드를 파일로 내보내게 합니다.

### 코드 생성과 복사

```bash
dotnet build Generator.csproj -c Release --no-incremental
```

생성된 파일은 `obj/Release/net10.0/generated/Sdp.SourceGenerator/Sdp.SourceGenerator.SdpIncrementalGenerator/` 에 만들어집니다. 이 폴더의 `.cs` 파일을 모두 `Assets/Sdp/Generated` 에 복사합니다.

- 빌드하기 전에 위의 `generated` 폴더를 지웁니다. 레코드를 지워도 그 레코드의 파일이 이 폴더에 남아 있을 수 있습니다.
- 복사하기 전에 `Assets/Sdp/Generated` 의 기존 `.cs` 파일을 지웁니다. 지운 레코드의 코드가 남아 있으면 유니티에서 컴파일 오류가 납니다.
- 레코드, 테이블, `GameStaticData` 를 고칠 때마다 다시 생성해야 합니다. 지우기, 빌드, 복사를 스크립트 하나로 묶어 둡니다.

## C# 9 에 맞춰 선언하기

Unity 2021.3 과 Unity 6000.6 의 컴파일러는 C# 9 까지 지원하고 런타임은 .NET Standard 2.1 입니다. 소스 제너레이터를 넣는 방법과 상관없이 그 뒤에 나온 문법과 타입은 다음처럼 바꿔 적습니다.

|쓸 수 없는 것|유니티에서|
|-|-|
|클래스의 기본 생성자 `class GameStaticData(ILogger logger)`|일반 생성자|
|본문 없는 클래스 `class ItemTable : StaticDataTable<ItemRecord>;`|빈 중괄호를 적은 클래스|
|파일 범위 네임스페이스 `namespace MyGame;`|중괄호 네임스페이스|
|파라미터의 Attribute 안에서 같은 레코드의 파라미터를 가리키는 `nameof(Kind)`|문자열 `"Kind"`. Unity 2021.3 에서 확인한 제약입니다|
|`DateOnly`, `TimeOnly`|`DateTime`. 앞의 두 타입은 .NET Standard 2.1 에 없습니다|

```csharp
public sealed partial class ItemTable : StaticDataTable<ItemRecord>
{
}

public sealed partial class GameStaticData : StaticDataManager<GameStaticData.TableSet>
{
    public GameStaticData(ILogger logger)
        : base(logger)
    {
    }

    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

`using UnityEngine;` 이 있는 파일에서는 `ILogger` 가 `UnityEngine.ILogger` 와 겹쳐 컴파일 오류가 납니다. 그런 파일에서는 `Microsoft.Extensions.Logging.ILogger` 로 풀어 적습니다.

레코드를 컴파일하려면 `IsExternalInit` 타입이 필요한데 Unity 2021.3 과 Unity 6000.6 에는 없습니다. 다음 파일을 유니티 프로젝트에 하나 둡니다.

```csharp
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit
    {
    }
}
```

## CSV 로드

추출한 CSV 는 `Assets/StreamingAssets` 아래에 둡니다. 플랫폼에 따라 두 가지 방법으로 읽습니다.

|방법|쓸 수 있는 곳|
|-|-|
|`LoadAsync(폴더 경로)`|CSV 가 파일로 있는 플랫폼. Sdp 가 `File` 로 읽습니다|
|`LoadAsync(읽기 델리게이트)`|모든 플랫폼. 안드로이드의 StreamingAssets 는 APK 안에 있어 `File` 로 읽을 수 없으므로 이 방법을 씁니다. 서버에서 내려받는 CSV 도 이 방법으로 읽습니다|

### 폴더 경로로 로드

```csharp
var staticData = new GameStaticData(new UnityDebugLogger());
await staticData.LoadAsync(Path.Combine(Application.streamingAssetsPath, "Csv"));
```

### 읽기 델리게이트로 로드

읽기 델리게이트는 CSV 파일 이름을 받아 그 내용을 돌려주는 함수입니다. 파일 이름은 `GameItems.Items.csv` 같은 `{파일}.{시트}.csv` 형태입니다.

```csharp
public sealed class StaticDataLoader : MonoBehaviour
{
    private async void Start()
    {
        var csvRootUrl = ToUrl(Application.streamingAssetsPath + "/Csv");

        var staticData = new GameStaticData(new UnityDebugLogger());
        await staticData.LoadAsync(fileName => DownloadTextAsync(csvRootUrl + "/" + Uri.EscapeDataString(fileName)));

        var sword = staticData.Current.ItemTable.Get(2);
        Debug.Log(sword.Name);
    }

    private static Task<string> DownloadTextAsync(string url)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var request = UnityWebRequest.Get(url);
        var operation = request.SendWebRequest();
        operation.completed += _ =>
        {
            try
            {
                if (request.result != UnityWebRequest.Result.Success)
                {
                    completion.SetException(new IOException(url + ": " + request.error));
                    return;
                }

                completion.SetResult(Encoding.UTF8.GetString(request.downloadHandler.data));
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
            finally
            {
                request.Dispose();
            }
        };

        return completion.Task;
    }

    private static string ToUrl(string path)
    {
        if (path.Contains("://"))
        {
            return path;
        }

        return new Uri(path).AbsoluteUri;
    }
}
```

- Sdp 는 읽기 델리게이트를 CSV 파일마다 한 번 호출합니다. 같은 CSV 를 읽는 테이블이 여럿이어도 한 번입니다.
- 읽기 델리게이트는 모두 `LoadAsync` 를 호출한 스레드에서 호출됩니다. `Start` 에서 호출했다면 메인 스레드이므로 `UnityWebRequest` 를 쓸 수 있습니다.
- 읽기 델리게이트가 던진 예외는 `LoadAsync` 가 던지는 `AggregateException` 에 그대로 담깁니다. Sdp 가 파일 이름을 붙여 주지 않으므로 위 예제처럼 예외에 주소를 넣어 던집니다.
- `UnityDebugLogger` 는 `Microsoft.Extensions.Logging.ILogger` 를 구현해 `Debug.Log` 로 내보내는 클래스입니다. 프로젝트에서 직접 만듭니다.

## 메인 스레드와 로드

Sdp 는 읽기 델리게이트가 돌려준 `Task` 를 기다린 뒤 CSV 파싱과 검증을 이어서 합니다. 위 예제를 Unity 2021.3 의 에디터와 IL2CPP 빌드에서 돌려 각 일이 어느 스레드에서 실행되는지 확인했습니다.

|하는 일|실행되는 스레드|
|-|-|
|읽기 델리게이트 호출|메인 스레드|
|CSV 파싱과 검증|스레드 풀의 여러 스레드. 테이블끼리 병렬로 로드됩니다|
|`await staticData.LoadAsync(...)` 뒤의 코드|메인 스레드|

로드하는 동안 메인 스레드는 멈추지 않습니다. 로드가 끝난 뒤에는 유니티 오브젝트를 다루는 코드를 바로 적어도 됩니다.

예제의 `TaskCreationOptions.RunContinuationsAsynchronously` 는 `Task` 를 끝내는 `completed` 콜백 안에서 파싱이 이어서 실행되지 않도록 명시한 것입니다. 이 옵션을 빼고 실행했을 때도 결과는 같았습니다.

처음 로드가 끝나기 전에는 `Current` 가 `null` 입니다. `LoadAsync` 를 `await` 한 뒤에 조회합니다.

## 다음에 읽을 것

- `LoadAsync` 와 `Current`, 다시 로드하는 방법은 [로드 및 조회](./03-load.md) 에서 설명합니다.
- 추출과 로드 검사를 자동으로 실행하는 방법은 [빌드 파이프라인 구성 방법](./05-build-pipeline.md) 에서 설명합니다.
- 생성되는 코드의 종류와 확인하는 방법은 [소스 제너레이터](../reference/source-generator.md) 에서 설명합니다.
- Releases 에서 받는 파일은 [설치](../reference/installation.md) 에서 설명합니다.

---

[목차](../README.md)

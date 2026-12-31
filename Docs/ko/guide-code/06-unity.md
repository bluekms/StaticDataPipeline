# 유니티에서 사용

유니티 프로젝트에 Sdp 를 넣고 CSV 를 로드하는 방법을 설명합니다. 레코드, 테이블, `GameStaticData` 를 선언하는 방법은 서버와 같으므로 [시작하기](../01-getting-started.md) 를 먼저 끝낸 뒤 읽기를 권합니다.

Sdp 는 프로젝트를 빌드할 때 소스 제너레이터가 생성한 코드로 CSV 를 읽습니다. 실행 중에 리플렉션으로 타입을 조사하지 않으므로 IL2CPP 빌드와 코드 스트리핑에서도 그대로 동작합니다. `link.xml` 은 필요하지 않습니다.

다음 유니티 버전에서 로드와 조회가 되는 것을 확인했습니다.

|유니티|확인한 구성|
|-|-|
|Unity 2021.3|IL2CPP, Managed Stripping Level High 빌드|
|Unity 6.3|에디터와 Mono 빌드|

## 따라 하는 순서

1번과 2번은 유니티 버전에 따라 문서가 나뉘어 있습니다. 쓰는 버전의 문서를 따라 한 뒤 이 문서의 3번으로 돌아옵니다.

![유니티 버전에 따라 따라 하는 순서. Unity 6.0 이상은 Sdp.dll 과 의존 dll 넣기, 소스 제너레이터를 분석기로 넣기 순서이고 Unity 6.0 미만은 Sdp.dll 과 의존 dll 넣기, 유니티 밖에서 코드 생성하기 순서입니다. 그 뒤 C# 9 에 맞춰 선언하기와 CSV 로드는 같습니다.](./images/unity-setup-flow.svg)

|유니티|1번과 2번을 설명하는 문서|
|-|-|
|Unity 6.0 이상|[Unity 6.0 이상에 Sdp 넣기](./06a-unity-setup-6.md)|
|Unity 6.0 미만|[Unity 6.0 미만에 Sdp 넣기](./06b-unity-setup-before-6.md)|

Sdp 의 소스 제너레이터는 Roslyn 4.3 이상의 컴파일러에서 실행됩니다. 유니티에서는 Unity 6.0(버전 번호 6000.0)이 Roslyn 4.3 을 쓰는 첫 버전이어서 2번이 버전에 따라 달라집니다. 유니티 매뉴얼의 [Create and use a source generator](https://docs.unity3d.com/Manual/create-source-generator.html) 에서 버전을 골라 확인할 수 있습니다.

## 3. C# 9 에 맞춰 선언하기

Unity 2021.3 과 Unity 6.3 의 컴파일러는 C# 9 까지 지원하고 런타임은 .NET Standard 2.1 입니다. 소스 제너레이터를 넣는 방법과 상관없이 그 뒤에 나온 문법과 타입은 다음처럼 바꿔 적습니다.

|쓸 수 없는 것|유니티에서|
|-|-|
|클래스의 기본 생성자 `class GameStaticData(ILogger logger)`|생성자를 적지 않습니다. 로거를 넘길 때는 [로그 보기](#로그-보기) 처럼 일반 생성자를 적습니다|
|본문 없는 클래스 `class ItemTable : StaticDataTable<ItemRecord>;`|빈 중괄호를 적은 클래스|
|파일 범위 네임스페이스 `namespace MyGame;`|중괄호 네임스페이스|
|`record struct` 로 선언한 [강타입 래퍼](../reference/types/strongly-typed-wrappers.md) `readonly record struct ItemId(int Value)`|`sealed record ItemId(int Value)`|
|파라미터의 Attribute 안에서 같은 레코드의 파라미터를 가리키는 `nameof(Kind)`|문자열 `"Kind"`. Unity 2021.3 에서 확인한 제약입니다|
|`DateOnly`, `TimeOnly`|`DateTime`. 앞의 두 타입은 .NET Standard 2.1 에 없습니다|

```csharp
public partial class ItemTable : StaticDataTable<ItemRecord>
{
}

public partial class GameStaticData : StaticDataManager<GameStaticData.TableSet>
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

레코드를 컴파일하려면 `IsExternalInit` 타입이 필요한데 Unity 2021.3 과 Unity 6.3 에는 없습니다. 다음 파일을 유니티 프로젝트에 하나 둡니다.

```csharp
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit
    {
    }
}
```

## 4. CSV 로드

추출한 CSV 는 `Assets/StreamingAssets` 아래에 둡니다. 플랫폼에 따라 두 가지 방법으로 읽습니다.

|방법|쓸 수 있는 곳|
|-|-|
|`LoadAsync(폴더 경로)`|CSV 가 파일로 있는 플랫폼. Sdp 가 `File` 로 읽습니다|
|`LoadAsync(읽기 델리게이트)`|모든 플랫폼. 안드로이드의 StreamingAssets 는 APK 안에 있어 `File` 로 읽을 수 없으므로 이 방법을 씁니다. 서버에서 내려받는 CSV 도 이 방법으로 읽습니다|

### 폴더 경로로 로드

```csharp
var staticData = new GameStaticData();
await staticData.LoadAsync(Path.Combine(Application.streamingAssetsPath, "Csv"));
```

### 읽기 델리게이트로 로드

읽기 델리게이트는 CSV 파일 이름을 받아 그 내용을 돌려주는 함수입니다. 파일 이름은 `GameItems.Items.csv` 같은 `{파일}.{시트}.csv` 형태입니다.

```csharp
var staticData = new GameStaticData();
await staticData.LoadAsync(fileName => DownloadTextAsync(csvRootUrl + "/" + Uri.EscapeDataString(fileName)));
```

`csvRootUrl` 은 CSV 가 있는 주소이고 `DownloadTextAsync` 는 주소의 내용을 문자열로 돌려주는 프로젝트의 함수입니다. `UnityWebRequest` 로 만듭니다.

- Sdp 는 읽기 델리게이트를 CSV 파일마다 한 번 호출합니다. 같은 CSV 를 읽는 테이블이 여럿이어도 한 번입니다.
- 읽기 델리게이트는 모두 `LoadAsync` 를 호출한 스레드에서 호출됩니다. `Start` 에서 호출했다면 메인 스레드이므로 `UnityWebRequest` 를 쓸 수 있습니다.
- 읽기 델리게이트가 던진 예외는 `LoadAsync` 가 던지는 `AggregateException` 에 그대로 담깁니다. Sdp 가 파일 이름을 붙여 주지 않으므로 읽기 델리게이트에서 예외에 주소를 넣어 던집니다.
- `GameStaticData` 는 한 번 만들어 static 필드나 DI 컨테이너에 보관해 계속 씁니다.

## 메인 스레드와 로드

Sdp 는 읽기 델리게이트가 돌려준 `Task` 를 기다린 뒤 CSV 파싱과 검증을 이어서 합니다. `UnityWebRequest` 로 읽는 읽기 델리게이트를 넘겨 `Start` 에서 로드했을 때 각 일이 어느 스레드에서 실행되는지 Unity 2021.3 의 에디터와 IL2CPP 빌드에서 확인했습니다.

|하는 일|실행되는 스레드|
|-|-|
|읽기 델리게이트 호출|메인 스레드|
|CSV 파싱과 검증|스레드 풀의 여러 스레드. 테이블끼리 병렬로 로드됩니다|
|`await staticData.LoadAsync(...)` 뒤의 코드|메인 스레드|

로드하는 동안 메인 스레드는 멈추지 않습니다. 로드가 끝난 뒤에는 유니티 오브젝트를 다루는 코드를 바로 적어도 됩니다.

처음 로드가 끝나기 전에는 `Current` 가 `null` 입니다. `LoadAsync` 를 `await` 한 뒤에 조회합니다.

## 로그 보기

Sdp 는 로드에 걸린 시간과 실패한 로드의 오류를 `Microsoft.Extensions.Logging.ILogger` 에 남깁니다. 테이블마다 걸린 시간을 보려면 로거를 넘깁니다.

먼저 `GameStaticData` 에 `ILogger` 를 받는 생성자를 적습니다.

```csharp
public partial class GameStaticData : StaticDataManager<GameStaticData.TableSet>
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

유니티에는 `Microsoft.Extensions.Logging.ILogger` 를 구현한 클래스가 없습니다. 프로젝트에서 쓰는 로깅 라이브러리의 로거를 넘기거나 직접 구현합니다. 구현하는 방법은 Microsoft 문서의 [사용자 지정 로거 만들기](https://learn.microsoft.com/ko-kr/dotnet/core/extensions/logging/custom-provider#create-the-custom-logger) 에서 설명합니다.

레벨마다 남는 내용은 [로드 및 조회](./03-load.md#로그) 에서 설명합니다.

## 다음에 읽을 것

- `LoadAsync` 와 `Current`, 다시 로드하는 방법은 [로드 및 조회](./03-load.md) 에서 설명합니다.
- 추출과 로드 검사를 자동으로 실행하는 방법은 [빌드 파이프라인 구성 방법](./05-build-pipeline.md) 에서 설명합니다.
- 생성되는 코드의 종류와 확인하는 방법은 [소스 제너레이터](../reference/source-generator.md) 에서 설명합니다.
- Releases 에서 받는 파일은 [설치](../reference/installation.md) 에서 설명합니다.

---

[목차](../README.md)

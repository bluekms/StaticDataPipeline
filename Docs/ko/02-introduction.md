# 소개

**StaticDataPipeline (Sdp)** 은 Excel 에 적은 정적 데이터를 C# 레코드 선언으로 검증하고 불변 자료구조에 로드해 메모리에서 고속으로 조회하는 라이브러리입니다. 게임 서버와 클라이언트, 시뮬레이션 도구처럼 한 번 로드한 뒤 읽기만 하는 데이터에 적합합니다.

처음이라면 [시작하기](./01-getting-started.md) 를 먼저 따라 해 보세요. 이 문서는 Sdp 의 장점과 Sdp 가 어떤 단계에서 동작하는지를 설명합니다.

## 주요 장점

#### 데이터 작업자와 코드 작업자가 서로를 기다리지 않습니다

Excel 파일 이름, 시트 이름, 컬럼 이름을 합의하면 그때부터 데이터 작업자와 코드 작업자가 동시에 일할 수 있습니다. 작업하는 동안에는 사소한 변경이 자주 생깁니다. Sdp 를 쓰면 그런 변경을 하나하나 맞추려고 상대의 작업이 끝나기를 기다리지 않아도 됩니다. 데이터 작업자는 Excel 만 고치고 코드 작업자는 C# 선언만 고칩니다. Excel 과 C# 선언이 서로 맞지 않으면 추출기가 어느 시트의 어느 컬럼이 맞지 않는지 알려 줍니다.

#### 오류가 있다면 가장 이른 시점에 알립니다

프로그램을 실행해서 확인할 때보다 오류를 일찍 알 수 있어 고치는 시간이 줄어듭니다.

- **프로젝트를 빌드할 때** 소스 제너레이터가 선언의 결함을 `SDPxxxx` 오류로 알립니다.
- **CSV 를 추출할 때** 추출기가 셀 값을 검사합니다. 추출을 CI 에서 실행하면 잘못된 데이터를 머지하기 전에 알 수 있고 데이터 작업자가 자기 PC 에서 먼저 실행해 볼 수도 있습니다.
- **데이터를 로드할 때** `LoadAsync` 가 셀 값을 다시 검사하고 외래 키 값을 검사한 뒤 뷰를 빌드합니다.

#### 데이터 명세를 레코드 선언으로 관리합니다

타입, 컬럼, 외래 키 관계를 C# 레코드와 Attribute 로 표현합니다. 이 선언만으로 데이터를 로드하고 유효성 검사까지 수행합니다. 로드와 유효성 검사를 하는 코드는 프로젝트를 빌드할 때 소스 제너레이터가 자동으로 생성합니다.

#### 같은 선언에는 항상 같은 코드가 생성됩니다

AI 에게 데이터를 로드하는 코드를 맡기면 같은 요청에도 매번 다른 코드가 나올 수 있습니다. Sdp 는 소스 제너레이터가 선언을 읽어 코드를 생성하므로 선언이 같으면 생성되는 코드도 항상 같습니다. 리뷰할 때는 선언만 확인하면 됩니다.

#### 로드한 데이터는 바뀌지 않습니다

레코드가 불변이고 컬렉션도 `ImmutableArray`, `FrozenSet`, `FrozenDictionary` 같은 불변 타입입니다. 로드한 뒤에는 데이터를 실수로 바꿀 수 없습니다. [`FrozenSet`](https://learn.microsoft.com/ko-kr/dotnet/api/system.collections.frozen.frozenset-1) 과 [`FrozenDictionary`](https://learn.microsoft.com/ko-kr/dotnet/api/system.collections.frozen.frozendictionary-2) 는 빠른 조회에 특화된 자료구조입니다.

## 2.0 에서 달라진 것

1.x 는 실행 중에 리플렉션으로 레코드를 읽었습니다. 2.0 부터는 프로젝트를 빌드할 때 소스 제너레이터가 생성한 코드가 CSV 매핑, 테이블 로드, 외래 키 검증, 뷰 빌드를 모두 수행합니다.

- 실행 중에 리플렉션으로 타입을 조사하지 않으므로 로드가 빨라졌습니다.
- IL2CPP 같은 AOT 환경과 코드 스트리핑에서도 그대로 동작합니다.
- 선언의 결함을 실행할 때가 아니라 프로젝트를 빌드할 때 알 수 있습니다.
- Unity 2021 LTS 처럼 Sdp 의 소스 제너레이터를 실행할 수 없는 구 버전 유니티에서도 쓸 수 있습니다. 방법은 [유니티에서 사용](./guide-code/06-unity.md) 에서 설명합니다.

## Sdp 동작 흐름

사람이 직접 하는 일은 Excel 작성과 C# 선언 둘뿐입니다. 나머지는 빌드 파이프라인에서 자동으로 실행할 수 있습니다.

```mermaid
flowchart TB
    subgraph data["데이터 작업자"]
        Excel["Excel 파일"]
    end
    subgraph code["코드 작업자"]
        Record["C# 선언"]
    end
    subgraph build["빌드 파이프라인"]
        Extractor["추출기"]
        Compile["프로젝트 빌드"]
    end
    subgraph runtime["런타임"]
        Load["LoadAsync"]
        Current["Current 데이터 조회"]
    end
    Excel --> Extractor
    Record --> Extractor
    Record --> Compile
    Extractor -->|CSV| Load
    Compile -->|어셈블리| Load
    Load --> Current
    classDef human fill:#ffe8b3,stroke:#b8860b,color:#000
    classDef sdp fill:#cfe8ff,stroke:#1f6fb2,color:#000
    class Excel,Record human
    class Extractor,Compile,Load,Current sdp
```

노란색은 사람이 직접 만드는 것이고 파란색은 Sdp 가 하는 일입니다.

- **데이터 작업자** 는 Excel 파일에 데이터를 채웁니다.
- **코드 작업자** 는 레코드, 테이블, `StaticDataManager` 를 C# 으로 선언합니다.
- **빌드 파이프라인** 은 추출기 (`ExcelColumnExtractor`) 로 Excel 을 CSV 로 추출하고, 프로젝트를 빌드해 어셈블리를 만듭니다. 프로젝트를 빌드할 때 소스 제너레이터 (`Sdp.SourceGenerator`) 가 데이터를 로드하는 코드를 생성합니다.
- **런타임** 에는 `LoadAsync` 가 CSV 를 로드하고, 애플리케이션이 `Current` 로 테이블의 현재 스냅샷을 조회합니다.

## Sdp 시작하기

[시작하기](./01-getting-started.md) 한 페이지를 끝까지 따라 해 보세요. 설치부터 조회까지 핵심만 다루어 금방 끝납니다. 외래 키와 뷰 같은 기능은 안내 문서에서 이어서 다룹니다.

---

[목차](./README.md)

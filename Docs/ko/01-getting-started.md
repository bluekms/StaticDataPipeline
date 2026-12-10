# 시작하기

이 문서를 따라 하면 Excel 시트 세 개의 데이터를 C# 런타임에서 로드해 조회할 수 있게 됩니다. 설치는 1단계에서 설명하므로 다른 문서를 먼저 읽지 않아도 됩니다.

끝까지 따라 하면 다음을 만들게 됩니다.

- 시트 세 개가 있는 Excel 파일 `GameItems.xlsx`
- 시트마다 하나씩 선언한 레코드와 테이블
- 테이블 세 개를 `LoadAsync` 한 번으로 동시에 로드하는 `GameStaticData`
- 로드한 테이블에서 키로 행을 찾아 출력하는 프로그램

Sdp 의 핵심만 다룹니다. 외래 키와 뷰 같은 기능은 [다음에 읽을 것](#다음에-읽을-것) 의 문서에서 설명합니다.

## 사람이 하는 일

Sdp 를 쓸 때 사람이 직접 만드는 것은 Excel 파일과 C# 선언 둘뿐입니다. **데이터 작업자** 는 Excel 을 채우고 **코드 작업자** 는 C# 으로 레코드를 선언합니다. Excel 파일 이름, 시트 이름, 컬럼 이름만 합의하면 데이터 작업자와 코드 작업자는 서로를 기다리지 않고 일할 수 있습니다.

```mermaid
flowchart TB
    subgraph code["코드 작업자"]
        S1["1 ~ 3. 설치와 선언"]
        S4["4. 프로젝트 빌드"]
        S1 --> S4
    end
    subgraph data["데이터 작업자"]
        S5["5. 시트 작성"]
    end
    subgraph build["빌드 파이프라인"]
        S6["6. CSV 추출"]
    end
    subgraph runtime["런타임"]
        S7["7. 로드 및 조회"]
    end
    S1 -->|레코드| S6
    S5 -->|Excel| S6
    S6 -->|CSV| S7
    S4 -->|어셈블리| S7
    classDef human fill:#ffe8b3,stroke:#b8860b,color:#000
    classDef sdp fill:#cfe8ff,stroke:#1f6fb2,color:#000
    class S1,S5 human
    class S4,S6,S7 sdp
```

노란색은 사람이 직접 만드는 단계이고 파란색은 Sdp 가 처리하는 단계입니다.

2 ~ 4단계와 5단계는 동시에 진행해도 됩니다. 데이터 작업자와 코드 작업자가 만든 것은 6단계에서 합쳐집니다. 추출기가 레코드와 Excel 을 둘 다 읽기 때문입니다.

## 1. 설치

.NET 10 SDK 가 필요합니다.

[Releases 페이지](https://github.com/bluekms/StaticDataPipeline/releases) 에서 파일 둘을 받습니다.

- `Sdp-v<버전>.zip`
- `Sdp.Tools-v<버전>-win-x64.zip` (Linux 에서는 `Sdp.Tools-v<버전>-linux-x64.zip`)

콘솔 프로젝트를 하나 만듭니다.

```bash
dotnet new console -o MyGame
```

`Sdp-v<버전>.zip` 은 `MyGame/libs` 폴더에 풉니다. 도구 zip 에 든 추출기 `ExcelColumnExtractor.exe` 는 `MyGame` 폴더에 둡니다. 추출기는 6단계에서 씁니다.

`MyGame/MyGame.csproj` 에 다음을 추가합니다.

```xml
<ItemGroup>
  <Reference Include="Sdp">
    <HintPath>libs\net10.0\Sdp.dll</HintPath>
  </Reference>
  <Analyzer Include="libs\analyzers\Sdp.SourceGenerator.dll" />
  <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="9.0.7" />
</ItemGroup>
```

- `Sdp.dll` 은 Attribute 와 `StaticDataTable`, `StaticDataManager` 를 정의한 라이브러리입니다.
- `Sdp.SourceGenerator.dll` 은 프로젝트를 빌드할 때 CSV 를 읽는 코드를 생성합니다. 실행할 때 쓰는 라이브러리가 아니므로 `<Analyzer>` 로 지정해 **분석기로** 참조합니다.
- `Microsoft.Extensions.Logging.Abstractions` 는 `Sdp.dll` 이 쓰는 패키지입니다. dll 을 직접 참조하면 함께 참조되지 않으므로 따로 추가합니다.

이 문서에서 만들 폴더는 다음과 같습니다.

```
MyGame/
├── MyGame.csproj
├── ExcelColumnExtractor.exe
├── libs/               Sdp-v<버전>.zip 을 푼 폴더
│   ├── net10.0/
│   │   └── Sdp.dll
│   └── analyzers/
│       └── Sdp.SourceGenerator.dll
├── Program.cs          7단계
├── GameStaticData.cs   3단계
├── Records/            2단계
│   └── GameRecords.cs
├── Excels/             5단계
│   └── GameItems.xlsx
└── csv/                6단계에서 만들어짐
```

Releases 의 다른 파일과 도구가 내는 문구의 언어는 [설치](./reference/installation.md) 에서 설명합니다. 유니티 프로젝트라면 이 문서를 끝낸 뒤 [유니티에서 사용](./guide-code/07-unity.md) 을 이어서 읽으세요.

## 2. 레코드 선언

`Records/GameRecords.cs` 를 만듭니다.

```csharp
using Sdp.Attributes;

public enum ItemCategory
{
    Consumable,
    Weapon,
    Armor,
}

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    [Range(0, 1_000_000)] int Price,
    ItemCategory Category);

[StaticDataRecord("GameItems", "Heroes")]
public sealed partial record HeroRecord(
    int Id,
    string Name,
    int Level);

[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    [RegularExpression(@"^.{1,50}$")] string Title,
    int RewardItemId);
```

- **`[StaticDataRecord("파일", "시트")]`** 의 첫 인자는 확장자를 뺀 Excel 파일 이름이고 둘째 인자는 시트 이름입니다. `ItemRecord` 는 `GameItems.xlsx` 의 `Items` 시트를 읽고 추출한 CSV 는 `GameItems.Items.csv` 가 됩니다.
- **파라미터 이름이 곧 시트의 헤더 이름** 입니다.
- **`partial`** 은 꼭 붙입니다. 직접 선언한 타입에 소스 제너레이터가 코드를 덧붙이기 때문입니다. 레코드, 테이블, TableSet, `StaticDataManager` 를 상속한 타입 모두 `partial` 로 선언합니다.
- **`[Key]`** 는 `Id` 값이 행마다 다른지 검사합니다. `[Key]` 를 붙인 파라미터는 이 레코드를 찾는 키가 되고 소스 제너레이터가 테이블에 키로 찾는 `Get`, `TryGet` 을 만듭니다.
- **`[Range(0, 1_000_000)]`** 은 `Price` 값이 0 에서 1,000,000 사이인지 검사합니다.
- **`[RegularExpression(@"^.{1,50}$")]`** 은 `Title` 값이 정규식에 맞는지 검사합니다. 여기서는 1 ~ 50자입니다.

세 Attribute 의 검사는 6단계에서 CSV 를 추출할 때와 7단계에서 로드할 때 둘 다 실행됩니다. 그래서 데이터 작업자는 데이터를 올리기 전에 자기 PC 에서 추출기를 실행해 값을 확인할 수 있습니다.

## 3. 테이블과 StaticDataManager 선언

`GameStaticData.cs` 를 만듭니다. 테이블은 `StaticDataTable<레코드>` 를 상속하고 `GameStaticData` 는 `StaticDataManager<TableSet>` 을 상속합니다.

```csharp
using Microsoft.Extensions.Logging;
using Sdp.Manager;
using Sdp.Table;

public sealed partial class ItemTable : StaticDataTable<ItemRecord>;

public sealed partial class HeroTable : StaticDataTable<HeroRecord>;

public sealed partial class QuestTable : StaticDataTable<QuestRecord>;

public sealed partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable,
        QuestTable QuestTable);
}
```

- 테이블의 본문은 비워 둡니다. 이렇게만 선언해도 테이블의 `Records` 에서 시트의 모든 레코드를 읽을 수 있습니다. `Records` 는 CSV 에 입력된 행 순서를 유지합니다.
- `ItemRecord` 에는 `[Key]` 가 있으므로 소스 제너레이터가 `ItemTable` 에 `Get(int key)` 와 `TryGet` 을 만듭니다. `[Key]` 가 없는 `HeroTable`, `QuestTable` 에는 만들지 않습니다. 키가 아닌 컬럼으로 찾아야 하면 테이블에 인덱스를 직접 정의합니다. 방법은 [레코드와 테이블 추가](./guide-code/01-record-and-table.md) 에서 설명합니다.
- `GameStaticData` 가 로드할 테이블은 **TableSet** 레코드의 파라미터로 적습니다. 시트가 추가되면 TableSet 의 파라미터 목록에 한 줄을 더합니다.
- 레코드, 테이블, TableSet, `GameStaticData` 는 같은 프로젝트에 있어야 합니다.

## 4. 프로젝트 빌드

여기까지 진행했으면 프로젝트를 빌드합니다.

```bash
dotnet build
```

Excel 이나 CSV 가 없어도 진행할 수 있습니다.

빌드가 `SDP` 로 시작하는 오류로 멈추면 선언에 결함이 있습니다. `partial` 을 빠뜨린 경우가 가장 흔합니다. 각 오류의 뜻과 고치는 법은 [진단 코드](./reference/diagnostics.md) 에서 설명합니다.

## 5. 시트 작성

`Excels/GameItems.xlsx` 를 만들고 `Items`, `Heroes`, `Quests` 세 시트를 둡니다. 시트마다 `A1` 부터 헤더 한 행을 적고 그 아래에 데이터를 채웁니다. 헤더에는 2단계에서 적은 파라미터 이름을 그대로 씁니다.

`Items` 시트:

|       | **A** | **B**  | **C** | **D**      |
|-------|-------|--------|-------|------------|
| **1** | Id    | Name   | Price | Category   |
| **2** | 1     | Potion | 100   | Consumable |
| **3** | 2     | Sword  | 5000  | Weapon     |
| **4** | 3     | Shield | 4000  | Armor      |

`Heroes` 시트:

|       | **A** | **B**  | **C** |
|-------|-------|--------|-------|
| **1** | Id    | Name   | Level |
| **2** | 1     | Knight | 10    |
| **3** | 2     | Archer | 8     |

`Quests` 시트:

|       | **A** | **B**         | **C**        |
|-------|-------|---------------|--------------|
| **1** | Id    | Title         | RewardItemId |
| **2** | 1     | First Steps   | 1            |
| **3** | 2     | Forge a Sword | 2            |

- `Category` 에는 enum 멤버 이름을 적습니다. 대소문자를 구분합니다.
- 메모처럼 레코드에 없는 컬럼을 시트에 더 두어도 됩니다. 추출기는 레코드에 필요한 컬럼만 추출합니다.
- 이 예제는 헤더가 짧고 레코드의 스키마가 단순해서 손으로 적어도 됩니다. 스키마가 복잡한 레코드의 헤더는 [표준 헤더 생성기](./guide-code/02-standard-header.md) 로 만들어 시트에 붙여 넣습니다.

## 6. CSV 추출

1단계에서 받은 추출기를 `MyGame` 폴더에서 실행합니다.

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv
```

|인자|뜻|
|-|-|
|`--record-path`|레코드 `.cs` 파일이 있는 폴더|
|`--excel-path`|Excel 파일이 있는 폴더|
|`--output-path`|CSV 를 쓸 폴더|

Linux 에서는 실행 파일 이름만 `ExcelColumnExtractor` 로 바꿉니다.

추출기는 `csv` 폴더에 시트마다 CSV 를 하나씩 만듭니다. 파일 이름은 `{파일}.{시트}.csv` 형태입니다.

```
csv/
├── GameItems.Items.csv
├── GameItems.Heroes.csv
└── GameItems.Quests.csv
```

`GameItems.Items.csv`:

```
Id,Name,Price,Category
1,Potion,100,Consumable
2,Sword,5000,Weapon
3,Shield,4000,Armor
```

추출기는 CSV 를 만들면서 레코드가 요구하는 헤더가 시트에 있는지, 셀 값이 타입에 맞는지, `[Range]` 와 `[RegularExpression]` 을 지키는지, enum 이름이 맞는지를 함께 검사합니다. 하나라도 맞지 않으면 어느 시트의 어느 컬럼인지 로그에 남긴 뒤 0 이 아닌 종료 코드를 반환합니다.

`Items` 시트의 `Price` 하나를 `2000000` 으로 바꾸고 다시 실행해 보세요. `[Range(0, 1_000_000)]` 을 벗어나므로 추출이 실패합니다. 확인했으면 값을 되돌립니다.

## 7. 로드 및 조회

`Program.cs` 를 다음으로 바꿉니다.

```csharp
using Microsoft.Extensions.Logging.Abstractions;

var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
await staticData.LoadAsync("./csv");

var tables = staticData.Current;

var sword = tables.ItemTable.Get(2);
Console.WriteLine($"{sword.Name}: {sword.Price}");

foreach (var quest in tables.QuestTable.Records)
{
    Console.WriteLine($"{quest.Id} {quest.Title}");
}
```

```bash
dotnet run
```

```
Sword: 5000
1 First Steps
2 Forge a Sword
```

- `LoadAsync` 에 CSV 폴더 경로를 넘기면 TableSet 의 모든 테이블을 로드하고 검증합니다.
- `LoadAsync` 를 다시 호출하면 새 데이터를 로드합니다. 로드와 검증이 끝나기 전까지는 기존 테이블을 계속 조회할 수 있고 끝나면 `Current` 를 새 데이터로 atomic swap 합니다.
- 테이블 호출은 반드시 `Current` 한 곳을 통해야 합니다. 테이블을 따로 보관해 두고 쓰면 `LoadAsync` 를 다시 호출한 뒤에 이전 데이터와 새 데이터가 섞일 수 있습니다. 자세한 내용은 [로드 및 조회](./guide-code/04-load.md) 에서 설명합니다.
- 실행할 때 필요한 것은 빌드한 어셈블리와 `csv` 폴더뿐입니다. Excel 과 추출기는 필요하지 않습니다.

시트가 추가되면 레코드 하나, 테이블 하나, TableSet 파라미터 하나를 더하고 2단계부터 7단계까지를 되풀이합니다.

## 다음에 읽을 것

|내용|문서|
|-|-|
|시트를 작성하는 방법|[시트 작성](./guide-data/01-sheet.md)|
|데이터를 올리기 전에 확인하는 방법|[추출해서 데이터 확인](./guide-data/02-extract.md)|
|복잡한 스키마의 레코드를 위한 헤더 작성법|[표준 헤더 생성과 사용](./guide-code/02-standard-header.md)|
|키가 아닌 컬럼으로 조회하는 방법|[레코드와 테이블 추가](./guide-code/01-record-and-table.md)|
|다른 시트의 값을 참조하는 컬럼의 검증|[테이블 사이의 참조 검증](./guide-code/03-foreign-keys.md)|
|서버에서 데이터를 다시 로드하는 방법|[로드 및 조회](./guide-code/04-load.md)|
|CI 에서 추출을 실행하는 방법|[빌드 파이프라인 구성 방법](./guide-code/06-build-pipeline.md)|
|유니티에서 사용하는 방법|[유니티에서 사용](./guide-code/07-unity.md)|
|Sdp 의 장점과 동작 흐름|[소개](./02-introduction.md)|

---

[목차](./README.md)

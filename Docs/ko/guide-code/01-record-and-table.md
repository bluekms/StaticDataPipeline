# 레코드와 테이블 추가

시트 하나를 프로그램에서 쓰려면 레코드 하나와 테이블 하나를 선언합니다. 이 문서는 [시작하기](../01-getting-started.md) 의 `GameItems` 예제를 이어 쓰면서 선언하는 방법과 테이블에서 행을 찾는 방법을 설명합니다.

|선언|하는 일|
|-|-|
|레코드|시트의 한 행이 어떤 컬럼으로 이루어지는지 정합니다|
|테이블|로드한 레코드를 모두 담고 행을 찾는 방법을 제공합니다|
|TableSet|`StaticDataManager` 가 로드할 테이블의 목록입니다|

## 레코드 선언

레코드는 `[StaticDataRecord]` 를 붙인 `partial record` 로 선언합니다. 파라미터 하나가 시트의 컬럼 하나입니다.

```csharp
using Sdp.Attributes;

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    int Price);
```

- 첫 인자는 확장자를 뺀 Excel 파일 이름이고 둘째 인자는 시트 이름입니다. 추출한 CSV 의 이름은 `GameItems.Items.csv` 가 됩니다.
- 파라미터 이름이 시트의 헤더 이름입니다. 대소문자까지 같아야 합니다.
- 시트에는 레코드에 없는 컬럼이 더 있어도 됩니다. 추출기는 레코드에 있는 컬럼만 추출합니다.
- `partial` 은 꼭 붙입니다. 소스 제너레이터가 CSV 를 읽는 코드를 이 레코드에 덧붙입니다.

### 시트마다 헤더가 시작하는 셀이 다를 때

헤더가 시작하는 셀은 추출기를 실행할 때 `--start-cell` 로 정합니다. 어떤 시트만 다른 셀에서 시작한다면 그 레코드의 셋째 인자에 셀 주소를 적습니다.

```csharp
[StaticDataRecord("GameItems", "Heroes", "B3")]
public sealed partial record HeroRecord(
    [Key] int Id,
    string Name,
    int Level);
```

셋째 인자를 적은 레코드는 `--start-cell` 과 상관없이 그 셀에서 읽습니다.

## 컬럼에 조건 붙이기

파라미터의 타입과 Attribute 로 컬럼의 값이 지켜야 할 조건을 정합니다. 조건은 CSV 를 추출할 때와 데이터를 로드할 때 둘 다 검사합니다.

```csharp
public enum ItemCategory
{
    Consumable,
    Weapon,
    Armor,
}

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    [ColumnName("ItemName")] string Name,
    [Range(0, 1_000_000)] int Price,
    ItemCategory Category,
    [NullString("-")] string? Description);
```

이 레코드가 읽는 `Items` 시트는 다음과 같습니다. [시작하기](../01-getting-started.md) 의 시트에서 `Name` 헤더를 `ItemName` 으로 바꾸고 `Description` 과 `Memo` 컬럼을 더했습니다.

|       | **A** | **B**    | **C** | **D**      | **E**       | **F**        |
|-------|-------|----------|-------|------------|-------------|--------------|
| **1** | Id    | ItemName | Price | Category   | Description | Memo         |
| **2** | 1     | Potion   | 100   | Consumable | Heals 50 HP | 초반 보상    |
| **3** | 2     | Sword    | 5000  | Weapon     | -           |              |
| **4** | 3     | Shield   | 4000  | Armor      | -           | 밸런스 확인  |

`Memo` 는 레코드에 없는 컬럼입니다. 시트에 두어도 추출되지 않습니다.

|선언|뜻|
|-|-|
|`[ColumnName("ItemName")]`|시트의 헤더 이름이 파라미터 이름과 다를 때 적습니다. 이 컬럼의 헤더는 `ItemName` 입니다|
|`[Range(0, 1_000_000)]`|값이 0 에서 1,000,000 사이여야 합니다|
|`ItemCategory Category`|enum 타입이면 셀에 멤버 이름을 적습니다. 대소문자를 구분합니다|
|`[NullString("-")] string?`|값이 없을 수 있는 컬럼입니다. 셀에 `-` 를 적으면 `null` 로 읽습니다|

- 값이 없을 수 있는 컬럼은 타입을 nullable 로 선언하고 `[NullString]` 을 꼭 함께 붙입니다. 빠뜨리면 프로젝트 빌드가 `SDP0004` 오류로 멈춥니다.
- nullable 이 아닌 컬럼에는 `[NullString]` 을 붙일 수 없습니다.
- 무엇을 값이 없다는 표시로 쓸지는 데이터 작업자와 함께 정합니다. [시트 작성](../guide-data/01-sheet.md) 에서 데이터 작업자에게 안내하는 내용과 맞춥니다.

이 밖의 Attribute 는 [목차의 찾아보기](../README.md#5-찾아보기) 에서 하나씩 설명합니다. 한 컬럼에 값을 여러 개 담거나 레코드 안에 레코드를 두는 방법은 [컬렉션](../reference/types/collections.md) 과 [중첩 레코드](../reference/types/nested-records.md) 에서 설명합니다. 그런 레코드의 헤더는 [표준 헤더 생성과 사용](../guide-common/standard-header.md) 을 따라 만듭니다.

## 테이블 선언

테이블은 `StaticDataTable<레코드>` 를 상속한 `partial class` 로 선언합니다. 조회할 방법을 더하지 않는다면 한 줄이면 됩니다.

```csharp
using Sdp.Table;

public sealed partial class ItemTable : StaticDataTable<ItemRecord>;

public sealed partial class HeroTable : StaticDataTable<HeroRecord>;
```

선언한 테이블은 TableSet 의 파라미터로 적어야 로드됩니다.

```csharp
public sealed partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet>(logger)
{
    public sealed partial record TableSet(
        ItemTable ItemTable,
        HeroTable HeroTable);
}
```

- 테이블의 `Records` 로 시트의 모든 레코드를 읽습니다. `Records` 는 `ImmutableArray<ItemRecord>` 이고 CSV 의 행 순서를 유지합니다.
- 생성자를 선언하지 않으면 소스 제너레이터가 만듭니다. 직접 선언할 때는 `ImmutableArray<레코드>` 하나를 받는 생성자로 선언합니다.
- 레코드, 테이블, TableSet 은 같은 프로젝트에 선언합니다.

로드하는 방법은 [로드 및 조회](./03-load.md) 에서 설명합니다.

## 키로 찾기

레코드의 파라미터 하나에 `[Key]` 를 붙이면 소스 제너레이터가 테이블에 `Get` 과 `TryGet` 을 만듭니다. 테이블에는 따로 적을 것이 없습니다.

```csharp
var tables = staticData.Current;

var sword = tables.ItemTable.Get(2);

if (tables.ItemTable.TryGet(99, out var item))
{
    Console.WriteLine(item.Name);
}
```

|메서드|키가 없을 때|
|-|-|
|`Get(key)`|`KeyNotFoundException` 을 던집니다|
|`TryGet(key, out record)`|`false` 를 반환합니다|

`Get` 이 던지는 예외의 문구는 이렇습니다.

```
'ItemRecord'에서 '99' 키를 찾을 수 없습니다.
```

- `[Key]` 는 레코드마다 파라미터 하나에만 붙일 수 있고 nullable 파라미터에는 붙일 수 없습니다.
- `[Key]` 를 붙인 컬럼은 값이 행마다 달라야 합니다. 같은 값이 두 번 있으면 추출과 로드가 실패합니다.
- 소스 제너레이터는 `[Key]` 가 없는 레코드의 테이블에는 `Get` 과 `TryGet` 을 만들지 않습니다.
- 테이블에 키 타입을 받는 `Get` 이나 `TryGet` 을 직접 선언했다면 만들지 않습니다.
- `StaticDataTable` 을 직접 상속하지 않고 다른 테이블을 거쳐 상속한 테이블에도 만들지 않습니다.

### 키 인덱스를 만들지 않기

키는 있지만 키로 찾을 일이 없는 테이블에는 `[NoKeyIndex]` 를 붙입니다. `Get` 과 `TryGet` 을 만들지 않으므로 인덱스 하나만큼의 메모리와 로드 시간이 줄어듭니다.

```csharp
[NoKeyIndex]
public sealed partial class HeroTable : StaticDataTable<HeroRecord>;
```

`[NoKeyIndex]` 를 붙여도 키 값이 중복인지는 그대로 검사합니다.

## 키가 아닌 컬럼으로 찾기

키가 아닌 컬럼으로 찾으려면 테이블에 인덱스를 직접 둡니다. 인덱스는 두 가지입니다.

|인덱스|쓰는 경우|`Get` 의 결과|
|-|-|-|
|`UniqueIndex<레코드, 키>`|값이 행마다 다른 컬럼|레코드 하나. 없으면 `KeyNotFoundException`|
|`MultiIndex<레코드, 키>`|같은 값을 가진 행이 여럿인 컬럼|레코드 목록. 없으면 빈 목록|

이름으로 아이템 하나를 찾고 분류로 아이템 여럿을 찾는 테이블입니다.

```csharp
using System.Collections.Immutable;
using Sdp.Table;

public sealed partial class ItemTable : StaticDataTable<ItemRecord>
{
    private readonly UniqueIndex<ItemRecord, string> byName;
    private readonly MultiIndex<ItemRecord, ItemCategory> byCategory;

    public ItemTable(ImmutableArray<ItemRecord> records)
        : base(records)
    {
        byName = new UniqueIndex<ItemRecord, string>(records, x => x.Name);
        byCategory = new MultiIndex<ItemRecord, ItemCategory>(records, x => x.Category);
    }

    public ItemRecord GetByName(string name)
    {
        return byName.Get(name);
    }

    public IReadOnlyList<ItemRecord> GetByCategory(ItemCategory category)
    {
        return byCategory.Get(category);
    }
}
```

```csharp
var shield = tables.ItemTable.GetByName("Shield");
var weapons = tables.ItemTable.GetByCategory(ItemCategory.Weapon);
```

- 인덱스는 생성자에서 만듭니다. 생성자는 `ImmutableArray<ItemRecord>` 하나를 받아 `base` 에 넘깁니다.
- `[Key]` 로 만들어지는 `Get`, `TryGet` 은 인덱스를 직접 둔 테이블에서도 그대로 쓸 수 있습니다.
- `UniqueIndex` 에도 `TryGet` 이 있습니다. 값이 없을 수 있는 조회에는 `TryGet` 을 노출합니다.
- `UniqueIndex` 는 만들 때 값이 중복인지 검사합니다. 같은 이름의 아이템이 둘이면 `InvalidOperationException` 을 던지고 로드가 실패합니다. `LoadAsync` 는 이 예외를 `AggregateException` 의 `InnerExceptions` 에 담아 던집니다.

```
'ItemRecord'에 'Sword' 키가 중복되어 있습니다.
```

## 테이블에서 하는 추가 검증

컬럼 하나의 값은 `[Range]` 같은 Attribute 로 검사합니다. 여러 행을 함께 봐야 하는 규칙은 Attribute 로 적을 수 없으므로 테이블의 `Validate` 를 재정의해 검사합니다. 규칙을 어기면 예외를 던집니다.

모든 분류에 아이템이 하나 이상 있는지 검사하는 예입니다.

```csharp
public sealed partial class ItemTable : StaticDataTable<ItemRecord>
{
    protected override void Validate()
    {
        foreach (var category in Enum.GetValues<ItemCategory>())
        {
            if (!Records.Any(x => x.Category == category))
            {
                throw new InvalidOperationException($"'{category}' 분류의 아이템이 없습니다.");
            }
        }
    }
}
```

- `Validate` 는 테이블이 만들어진 바로 뒤에 호출됩니다. 예외를 던지면 로드가 실패합니다. 던진 예외는 `LoadAsync` 가 던지는 `AggregateException` 의 `InnerExceptions` 에 들어 있습니다.
- `Validate` 는 로드할 때만 실행됩니다. 추출기는 이 검사를 하지 않습니다. 컬럼 하나로 검사할 수 있는 규칙은 Attribute 로 선언해야 데이터 작업자가 추출할 때 미리 확인할 수 있습니다.
- 다른 테이블의 값을 가리키는 컬럼은 `Validate` 가 아니라 `[ForeignKey]` 로 검사합니다. 방법은 [테이블 사이의 참조 검증](./02-foreign-keys.md) 에서 설명합니다.

## 프로젝트를 빌드할 때 잡히는 실수

선언에 결함이 있으면 프로젝트 빌드가 `SDP` 로 시작하는 오류로 멈춥니다. Excel 이나 CSV 가 없어도 확인할 수 있습니다. 자주 보는 오류는 다음과 같습니다.

|오류|원인|고치는 방법|
|-|-|-|
|`SDP0001`|레코드에 `partial` 이 없습니다|레코드를 `partial record` 로 선언합니다|
|`SDP0203`|테이블에 `partial` 이 없습니다|테이블을 `partial class` 로 선언합니다|
|`SDP0016`|파라미터의 타입에 붙일 수 없는 Attribute 를 붙였습니다|Attribute 를 지우거나 타입을 고칩니다|

빌드 출력에는 오류 코드 뒤에 문제가 있는 타입의 이름이 나옵니다. 파라미터의 문제이면 파라미터 이름도 함께 나옵니다.

```
error SDP0001: [StaticDataRecord] 를 붙인 'ItemRecord' 레코드는 partial 로 선언해야 합니다
error SDP0203: StaticDataTable 을 상속한 'ItemTable' 테이블은 partial 로 선언해야 합니다
error SDP0016: 레코드 'ItemRecord'의 파라미터 'Name': 'string' 타입에는 [Range] Attribute 를 붙일 수 없습니다
```

실제 출력에는 줄 앞에 파일 경로와 줄 번호가 붙습니다. 이 문서의 예에서는 뺐습니다. 모든 오류의 뜻과 고치는 방법은 [진단 코드](../reference/diagnostics.md) 에서 설명합니다.

## 다음에 읽을 것

- 다른 시트의 값을 가리키는 컬럼은 [테이블 사이의 참조 검증](./02-foreign-keys.md) 에서 설명합니다.
- 선언한 테이블을 로드하고 다시 로드하는 방법은 [로드 및 조회](./03-load.md) 에서 설명합니다.
- 여러 테이블을 묶어 조회하는 방법은 [뷰 정의](./04-views.md) 에서 설명합니다.
- 테이블과 인덱스의 모든 멤버는 [`StaticDataTable`](../reference/classes/StaticDataTable.md), [`UniqueIndex`](../reference/classes/UniqueIndex.md), [`MultiIndex`](../reference/classes/MultiIndex.md) 에서 설명합니다.
- 추출과 로드에서 하는 검사의 전체 목록은 [유효성 검사](../reference/validation.md) 에서 설명합니다.

---

[목차](../README.md)

# `StaticDataTable`

시트 하나에서 로드한 레코드를 모두 담는 테이블의 기반 클래스입니다. 테이블마다 이 클래스를 상속한 타입을 하나 선언합니다.

## 선언

```csharp
namespace Sdp.Table;

public abstract class StaticDataTable<TRecord>
    where TRecord : notnull
```

|타입 인자|뜻|
|-|-|
|`TRecord`|이 테이블이 담는 레코드입니다. `[StaticDataRecord]` 를 붙인 레코드를 적습니다|

테이블은 `StaticDataTable<레코드>` 를 직접 상속한 `partial class` 로 선언합니다. 선언한 테이블은 TableSet 의 파라미터로 적어야 로드됩니다.

```csharp
using Sdp.Table;

public partial class ItemTable : StaticDataTable<ItemRecord>;
```

## 멤버

|멤버|설명|
|-|-|
|`protected StaticDataTable(ImmutableArray<TRecord> records)`|생성자입니다. 테이블에 생성자를 직접 선언할 때 `base(records)` 로 호출합니다|
|`public ImmutableArray<TRecord> Records { get; }`|시트의 모든 레코드입니다. CSV 의 행 순서를 유지합니다|
|`protected virtual void Validate()`|재정의해 여러 행을 함께 봐야 하는 규칙을 검사합니다. 규칙을 어기면 예외를 던집니다|

레코드에 `[Key]` 를 붙인 파라미터가 있으면 소스 제너레이터가 테이블에 다음 두 메서드를 만듭니다. `키` 는 `[Key]` 를 붙인 파라미터의 타입입니다.

|멤버|설명|
|-|-|
|`public 레코드 Get(키 key)`|키로 레코드 하나를 찾습니다. 없으면 `KeyNotFoundException` 을 던집니다|
|`public bool TryGet(키 key, out 레코드? record)`|키로 레코드 하나를 찾습니다. 없으면 `false` 를 반환합니다|

## 예제

키가 아닌 컬럼으로 찾는 인덱스와 추가 검증을 둔 테이블입니다.

```csharp
using System.Collections.Immutable;
using Sdp.Table;

public partial class ItemTable : StaticDataTable<ItemRecord>
{
    private readonly UniqueIndex<string, ItemRecord> byName;

    public ItemTable(ImmutableArray<ItemRecord> records)
        : base(records)
    {
        byName = new UniqueIndex<string, ItemRecord>(records, x => x.Name);
    }

    public ItemRecord GetByName(string name)
    {
        return byName.Get(name);
    }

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

```csharp
var tables = staticData.Current;

var sword = tables.ItemTable.Get(2);
var shield = tables.ItemTable.GetByName("Shield");
```

## 규칙

- 테이블은 `partial` 로 선언하고 `StaticDataTable<레코드>` 를 직접 상속합니다. 다른 클래스를 거쳐 상속할 수 없습니다.
- 테이블은 제네릭 타입으로 선언할 수 없고 제네릭 타입 안에 선언할 수도 없습니다. 다른 타입 안에 선언했다면 그 타입도 `partial` 이어야 합니다.
- 타입 인자로 적는 레코드에는 `[StaticDataRecord]` 가 붙어 있어야 합니다. 읽을 CSV 의 이름을 거기서 얻습니다.
- 생성자를 하나도 선언하지 않으면 소스 제너레이터가 `ImmutableArray<레코드>` 하나를 받는 생성자를 만듭니다. 생성자를 직접 선언했다면 만들지 않습니다. 이때는 `ImmutableArray<레코드>` 하나를 받는 생성자를 선언합니다. 로드할 때 이 생성자가 호출됩니다.
- `Get` 과 `TryGet` 은 다음 경우에 만들어지지 않습니다.
  - 레코드에 `[Key]` 를 붙인 파라미터가 없을 때
  - 테이블에 [`[NoKeyIndex]`](../attributes/NoKeyIndex.md) 를 붙였을 때
  - 테이블에 키 타입을 첫 파라미터로 받는 `Get` 이나 `TryGet` 을 직접 선언했을 때
- `Validate` 는 테이블이 만들어진 바로 뒤에 호출됩니다. `Validate` 안에서는 `Records`, `Get`, 생성자에서 만든 인덱스를 모두 쓸 수 있습니다.
- `Validate` 가 던진 예외는 `LoadAsync` 가 던지는 `AggregateException` 의 `InnerExceptions` 에 들어 있습니다. `Validate` 는 로드할 때만 실행되고 추출기는 이 검사를 하지 않습니다.
- `BuildKeyIndex` 는 소스 제너레이터가 재정의하는 메서드입니다. 직접 재정의하지 않습니다.
- 로드가 끝난 테이블은 바뀌지 않습니다. 여러 스레드에서 동시에 읽어도 됩니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0203`|테이블을 `partial` 로 선언하지 않았을 때|
|`SDP0232`|테이블이 `StaticDataTable` 을 다른 타입을 거쳐 상속했을 때|
|`SDP0215`|테이블의 레코드에 `[StaticDataRecord]` 가 없을 때|
|`SDP0012`|테이블이 제네릭 타입이거나 제네릭 타입 안에 선언되었을 때|
|`SDP0002`|테이블을 감싸는 타입이 `partial` 이 아닐 때|

각 진단의 문구와 고치는 방법은 [진단 코드](../diagnostics.md) 에서 설명합니다.

## 함께 읽을 것

- [레코드와 테이블 추가](../../guide-code/01-record-and-table.md#테이블-선언): 테이블 선언, [키로 찾기](../../guide-code/01-record-and-table.md#키로-찾기), [테이블에서 하는 추가 검증](../../guide-code/01-record-and-table.md#테이블에서-하는-추가-검증)
- [`UniqueIndex`](./UniqueIndex.md), [`MultiIndex`](./MultiIndex.md): 키가 아닌 컬럼으로 찾는 인덱스
- [`[Key]`](../attributes/Key.md), [`[NoKeyIndex]`](../attributes/NoKeyIndex.md)
- [`StaticDataManager`](./StaticDataManager.md): TableSet 과 로드
- [소스 제너레이터](../source-generator.md): 테이블에 생성되는 코드

---

[목차](../../README.md)

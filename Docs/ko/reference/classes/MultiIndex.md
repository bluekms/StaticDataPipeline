# `MultiIndex`

값이 같은 행이 여럿인 컬럼으로 레코드 목록을 찾는 인덱스입니다. 테이블이나 뷰의 생성자에서 만들어 두고 조회에 씁니다.

## 선언

```csharp
namespace Sdp.Table;

public sealed class MultiIndex<TKey, TRecord>
    where TRecord : notnull
    where TKey : notnull
```

|타입 인자|뜻|
|-|-|
|`TKey`|찾을 때 넘기는 값의 타입입니다|
|`TRecord`|목록의 원소 타입입니다. 테이블에서는 레코드입니다|

타입 인자는 키, 레코드 순서로 적습니다.

## 멤버

|멤버|설명|
|-|-|
|`public MultiIndex(IReadOnlyList<TRecord> records, Func<TRecord, TKey> keySelector)`|`records` 의 원소마다 `keySelector` 로 키를 얻어 키가 같은 원소끼리 묶습니다|
|`public IReadOnlyList<TRecord> Get(TKey key)`|키에 해당하는 원소의 목록을 반환합니다. 없으면 빈 목록을 반환합니다|

## 예제

분류로 아이템 여럿을 찾는 테이블입니다.

```csharp
using System.Collections.Immutable;
using Sdp.Table;

public partial class ItemTable : StaticDataTable<ItemRecord>
{
    private readonly MultiIndex<ItemCategory, ItemRecord> byCategory;

    public ItemTable(ImmutableArray<ItemRecord> records)
        : base(records)
    {
        byCategory = new MultiIndex<ItemCategory, ItemRecord>(records, x => x.Category);
    }

    public IReadOnlyList<ItemRecord> GetByCategory(ItemCategory category)
    {
        return byCategory.Get(category);
    }
}
```

```csharp
var weapons = tables.ItemTable.GetByCategory(ItemCategory.Weapon);
```

## 규칙

- 인덱스는 테이블이나 뷰의 생성자에서 만들어 `readonly` 필드에 둡니다. 만든 뒤에는 원소를 추가하거나 뺄 수 없습니다.
- 목록 안의 순서는 생성자에 넘긴 `records` 의 순서와 같습니다. 테이블의 `Records` 를 넘겼다면 CSV 의 행 순서입니다.
- `Get` 은 예외를 던지지 않습니다. 키가 없으면 빈 목록을 반환하므로 `TryGet` 은 없습니다.
- 키가 같은 원소가 여럿이어도 오류가 아닙니다. 값이 행마다 달라야 하는 컬럼에는 중복을 검사하는 [`UniqueIndex`](./UniqueIndex.md) 를 씁니다.

## 함께 읽을 것

- [레코드와 테이블 추가](../../guide-code/01-record-and-table.md#키가-아닌-컬럼으로-찾기): 키가 아닌 컬럼으로 찾기
- [`UniqueIndex`](./UniqueIndex.md), [`StaticDataTable`](./StaticDataTable.md)

---

[목차](../../README.md)

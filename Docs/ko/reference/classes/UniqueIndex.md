# `UniqueIndex`

값이 레코드마다 다른 컬럼으로 레코드 하나를 찾는 인덱스입니다. 테이블이나 뷰의 생성자에서 만들어 두고 조회에 씁니다.

## 선언

```csharp
namespace Sdp.Table;

public sealed class UniqueIndex<TKey, TRecord>
    where TRecord : notnull
    where TKey : notnull
```

|타입 인자|뜻|
|-|-|
|`TKey`|찾을 때 넘기는 값의 타입입니다|
|`TRecord`|찾아서 돌려받는 타입입니다. 테이블에서는 레코드이고 뷰에서는 뷰가 엮어 만든 타입이어도 됩니다|

타입 인자는 키, 레코드 순서로 적습니다.

## 멤버

|멤버|설명|
|-|-|
|`public UniqueIndex(IReadOnlyList<TRecord> records, Func<TRecord, TKey> keySelector)`|`records` 의 원소마다 `keySelector` 로 키를 얻어 인덱스를 만듭니다. 키가 같은 원소가 둘이면 `InvalidOperationException` 을 던집니다|
|`public TRecord Get(TKey key)`|키에 해당하는 원소를 반환합니다. 없으면 `KeyNotFoundException` 을 던집니다|
|`public bool TryGet(TKey key, out TRecord? record)`|키에 해당하는 원소가 있으면 `record` 에 담고 `true` 를 반환합니다. 없으면 `false` 를 반환합니다|

## 예제

이름으로 아이템 하나를 찾는 테이블입니다.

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
}
```

```csharp
var shield = tables.ItemTable.GetByName("Shield");
```

## 규칙

- 인덱스는 테이블이나 뷰의 생성자에서 만들어 `readonly` 필드에 둡니다. 만든 뒤에는 원소를 추가하거나 뺄 수 없습니다.
- 값이 없을 수 있는 조회에는 `TryGet` 을 노출합니다.
- 테이블의 생성자에서 키가 중복이면 그 테이블의 로드가 실패합니다. `LoadAsync` 는 이 예외를 `AggregateException` 의 `InnerExceptions` 에 담아 던집니다. 예외의 문구는 이렇습니다.

  ```
  'ItemRecord'에 'Sword' 키가 중복되어 있습니다.
  ```

- `Get` 이 던지는 `KeyNotFoundException` 의 문구는 이렇습니다.

  ```
  'ItemRecord'에서 '99' 키를 찾을 수 없습니다.
  ```

- 두 문구에 나오는 이름은 `TRecord` 로 적은 타입의 이름입니다.
- 같은 값을 가진 행이 여럿인 컬럼에는 [`MultiIndex`](./MultiIndex.md) 를 씁니다.
- `[Key]` 를 붙인 파라미터로 찾는 `Get` 과 `TryGet` 은 소스 제너레이터가 테이블에 만듭니다. 키 컬럼의 인덱스는 직접 두지 않아도 됩니다.

## 함께 읽을 것

- [레코드와 테이블 추가](../../guide-code/01-record-and-table.md#키가-아닌-컬럼으로-찾기): 키가 아닌 컬럼으로 찾기
- [뷰 정의](../../guide-code/04-views.md#뷰-선언): 뷰에서 인덱스를 쓰는 예
- [`MultiIndex`](./MultiIndex.md), [`StaticDataTable`](./StaticDataTable.md), [`StaticDataView`](./StaticDataView.md)

---

[목차](../../README.md)

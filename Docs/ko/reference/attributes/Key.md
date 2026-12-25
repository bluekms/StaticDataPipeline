# `[Key]`

레코드의 키인 파라미터를 표시하는 Attribute 입니다. 키 컬럼은 값이 행마다 달라야 하고 테이블에는 키로 레코드를 찾는 `Get` 과 `TryGet` 이 만들어집니다.

## 선언

```csharp
[Key]
```

인자가 없습니다. 레코드의 파라미터에 붙입니다.

## 예제

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    int Price);

public partial class ItemTable : StaticDataTable<ItemRecord>;
```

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

## 규칙

- 레코드마다 파라미터 하나에만 붙일 수 있습니다.
- nullable 파라미터에는 붙일 수 없습니다.
- 컬렉션 파라미터에는 붙일 수 없습니다. 붙이면 추출기와 표준 헤더 생성기가 오류를 냅니다. 프로젝트 빌드에서는 검사하지 않습니다.
- 키의 타입으로 쓰는 중첩 레코드 안에 컬렉션 파라미터가 있으면 C# 의 레코드가 컬렉션을 같은 객체인지로 비교하므로 키도 그렇게 비교됩니다. [컬렉션이 있는 레코드로 찾을 때](../types/collections.md#컬렉션이-있는-레코드로-찾을-때) 에서 설명합니다.
- 키 컬럼에 같은 값이 두 번 있으면 추출과 로드가 실패합니다.
- 키의 타입으로 강타입 래퍼와 enum 도 쓸 수 있습니다. [강타입 래퍼와 enum 키](../types/strongly-typed-wrappers.md) 에서 설명합니다.
- `[Key]` 가 없는 레코드의 테이블에는 `Get` 과 `TryGet` 이 만들어지지 않습니다.
- 테이블에 `[NoKeyIndex]` 를 붙였거나 키 타입을 받는 `Get` 이나 `TryGet` 을 직접 선언했다면 만들어지지 않습니다.
- `FrozenDictionary` 의 값으로 쓰는 레코드에는 `[Key]` 를 붙인 파라미터가 정확히 하나 있어야 합니다. 그 파라미터의 타입은 Dictionary 의 키 타입과 같아야 합니다.
- `[ForeignKey]` 가 가리키는 컬럼에 `[Key]` 가 없어도 됩니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0003`|한 레코드의 파라미터 둘 이상에 `[Key]` 를 붙였을 때|
|`SDP0017`|`FrozenDictionary` 의 값인 레코드에 `[Key]` 를 붙인 파라미터가 하나가 아닐 때|
|`SDP0018`|`FrozenDictionary` 의 키 타입이 값 레코드의 `[Key]` 파라미터의 타입과 다를 때|
|`SDP0022`|`[Key]` 를 붙인 파라미터가 nullable 일 때|
|`SDP0036`|`[Key]` 를 붙인 파라미터에 `[Ignore]` 를 함께 붙였을 때. 경고입니다|
|`SDP0037`|`[Key]` 를 붙인 파라미터의 enum 에 값이 없는 멤버가 있을 때|

## 함께 읽을 것

- [레코드와 테이블 추가의 키로 찾기](../../guide-code/01-record-and-table.md#키로-찾기): `Get` 이 던지는 예외의 문구
- [추출해서 데이터 확인의 자주 보는 오류](../../guide-data/02-extract.md#자주-보는-오류): 키가 중복일 때 추출기가 내는 문구
- [`[NoKeyIndex]`](./NoKeyIndex.md)
- [`StaticDataTable`](../classes/StaticDataTable.md)
- [컬렉션](../types/collections.md)
- [진단 코드](../diagnostics.md)

---

[목차](../../README.md)

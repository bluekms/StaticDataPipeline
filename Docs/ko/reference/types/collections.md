# 컬렉션

한 행에 같은 종류의 값을 여러 개 담는 파라미터의 타입입니다. 값은 여러 셀에 나누어 적거나 한 셀에 구분자로 이어 적습니다.

컬렉션은 다음 세 타입으로 선언합니다. `List<T>` 나 배열로 선언하면 프로젝트 빌드가 오류로 멈춥니다.

- [`ImmutableArray<T>`](#immutablearray): 원소를 적은 순서대로 담는 배열
- [`FrozenSet<T>`](#frozenset): 같은 원소를 두 번 적을 수 없는 Set
- [`FrozenDictionary<TKey, TValue>`](#frozendictionary): 키로 값을 찾는 Dictionary

세 타입 모두 만든 뒤에는 바꿀 수 없습니다. 그래서 로드한 데이터가 실수로 바뀌지 않습니다. 그중 [`FrozenSet<T>`](https://learn.microsoft.com/ko-kr/dotnet/api/system.collections.frozen.frozenset-1) 과 [`FrozenDictionary<TKey, TValue>`](https://learn.microsoft.com/ko-kr/dotnet/api/system.collections.frozen.frozendictionary-2) 는 빠른 조회에 특화된 자료구조입니다.

컬렉션은 nullable 로 선언할 수 없습니다. `ImmutableArray<int>?` 나 `FrozenSet<int>?` 처럼 `?` 를 붙이면 프로젝트 빌드가 오류로 멈춥니다. 중첩 레코드 안의 컬렉션 파라미터도 같습니다.

## ImmutableArray

`ImmutableArray<T>` 는 원소를 시트에 적은 순서대로 담습니다. 원소의 타입은 다음 셋 가운데 하나입니다.

- [단일 값](./single-values.md)
- [강타입 래퍼](./strongly-typed-wrappers.md)
- [중첩 레코드](./nested-records.md)

### 여러 셀에 나누어 적기

`[SingleColumnCollection]` 을 붙이지 않은 컬렉션은 원소마다 컬럼 하나를 씁니다. 헤더는 파라미터 이름 뒤에 `[0]`, `[1]` 을 차례로 붙입니다.

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    [Length(1, 3)] ImmutableArray<string> Tags);
```

|       | **A** | **B**  | **C**   | **D**      | **E**   |
|-------|-------|--------|---------|------------|---------|
| **1** | Id    | Name   | Tags[0] | Tags[1]    | Tags[2] |
| **2** | 1     | Potion | heal    | consumable | small   |
| **3** | 2     | Sword  | melee   | iron       | starter |

원소가 중첩 레코드이면 번호 뒤에 `.` 과 안쪽 파라미터의 이름을 이어 붙입니다. 선언과 시트는 [컬렉션 안의 중첩 레코드](./nested-records.md#컬렉션-안의-중첩-레코드) 에서 설명합니다.

|원소|헤더|
|-|-|
|단일 값|`Tags[0]`, `Tags[1]`|
|강타입 래퍼|`ItemIds[0]`, `ItemIds[1]`|
|중첩 레코드|`Drops[0].ItemId`, `Drops[0].Rate`, `Drops[1].ItemId`, `Drops[1].Rate`|

- 번호는 0 부터 빠짐없이 이어져야 합니다.
- 컬럼을 몇 개 둘 수 있는지는 [원소의 개수](#원소의-개수) 에서 설명합니다.

### 한 셀에 이어 적기

[`[SingleColumnCollection]`](../attributes/SingleColumnCollection.md) 을 붙이면 컬럼 하나를 쓰고 셀 안에서 구분자로 원소를 나눕니다. 헤더는 파라미터 이름입니다.

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    [SingleColumnCollection(",")] ImmutableArray<string> Tags);
```

|       | **A** | **B**  | **C**           |
|-------|-------|--------|-----------------|
| **1** | Id    | Name   | Tags            |
| **2** | 1     | Potion | heal,consumable |
| **3** | 2     | Sword  | melee, iron     |
| **4** | 3     | Shield |                 |

- 원소는 단일 값이나 강타입 래퍼여야 합니다. 중첩 레코드는 한 셀에 이어 적을 수 없습니다.
- 구분자를 생략하면 `,` 입니다. `[SingleColumnCollection(" / ")]` 처럼 여러 글자도 됩니다.
- 원소 앞뒤의 공백은 원소에 들어가지 않습니다.
- 셀이 비어 있으면 원소가 0개입니다. 다만 원소가 nullable 이고 `[NullString("")]` 을 붙인 컬렉션은 빈 셀이 `null` 원소 하나가 됩니다.
- `[Length]` 를 함께 붙이면 셀에 적은 원소의 개수를 검사합니다. 붙이지 않으면 개수를 검사하지 않습니다.

## FrozenSet

`FrozenSet<T>` 에는 같은 원소를 두 번 적을 수 없습니다. 두 번 적으면 추출과 로드가 실패합니다. 원소의 타입은 `ImmutableArray<T>` 와 같이 다음 셋 가운데 하나입니다.

- [단일 값](./single-values.md)
- [강타입 래퍼](./strongly-typed-wrappers.md)
- [중첩 레코드](./nested-records.md)

```csharp
[StaticDataRecord("GameItems", "Heroes")]
public sealed partial record HeroRecord(
    [Key] int Id,
    string Name,
    [Length(2)] FrozenSet<string> Traits,
    [SingleColumnCollection(",")] FrozenSet<int> UnlockLevels);
```

|       | **A** | **B**  | **C**     | **D**     | **E**        |
|-------|-------|--------|-----------|-----------|--------------|
| **1** | Id    | Name   | Traits[0] | Traits[1] | UnlockLevels |
| **2** | 1     | Knight | brave     | loyal     | 1,10,20      |
| **3** | 2     | Rogue  | quick     | sly       | 5,15         |

```csharp
var knight = tables.HeroTable.Get(1);
var unlocksAtTen = knight.UnlockLevels.Contains(10);
```

- 2행의 `Traits[0]` 과 `Traits[1]` 에 모두 `brave` 를 적거나 `UnlockLevels` 에 `1,10,1` 을 적으면 같은 원소를 두 번 적은 것입니다.
- 원소가 중첩 레코드이면 모든 파라미터의 값이 같을 때 같은 원소입니다.
- 헤더와 한 셀에 이어 적는 방법은 `ImmutableArray<T>` 와 같습니다.

## FrozenDictionary

`FrozenDictionary<TKey, TValue>` 는 중첩 레코드의 컬렉션을 키로 찾을 수 있게 만든 것입니다. 값은 중첩 레코드이고 그 레코드에서 `[Key]` 를 붙인 파라미터가 Dictionary 의 키가 됩니다. 헤더는 중첩 레코드의 컬렉션과 같습니다.

```csharp
public sealed record Slot(
    [Key] int Index,
    string ItemName);

[StaticDataRecord("GameItems", "Inventories")]
public sealed partial record InventoryRecord(
    [Key] int Id,
    [Length(2)] FrozenDictionary<int, Slot> Slots);
```

|       | **A** | **B**          | **C**             | **D**          | **E**             |
|-------|-------|----------------|-------------------|----------------|-------------------|
| **1** | Id    | Slots[0].Index | Slots[0].ItemName | Slots[1].Index | Slots[1].ItemName |
| **2** | 1     | 1              | Potion            | 2              | Sword             |

```csharp
var inventory = tables.InventoryTable.Get(1);
Console.WriteLine(inventory.Slots[2].ItemName);    // Sword
```

- 값 레코드에는 `[Key]` 를 붙인 파라미터가 정확히 하나 있어야 합니다.
- `TKey` 는 그 파라미터의 타입과 같아야 합니다.
- 한 행에 같은 키를 두 번 적으면 추출과 로드가 실패합니다.
- `TKey` 와 `TValue` 는 nullable 일 수 없습니다.
- `[SingleColumnCollection]` 을 붙일 수 없습니다.

### 키가 레코드일 때

키의 타입으로 레코드도 쓸 수 있습니다. 좌표로 타일을 찾는 예입니다.

```csharp
public sealed record Coordinate(
    int X,
    int Y);

public sealed record Tile(
    [Key] Coordinate Position,
    string Terrain);

[StaticDataRecord("GameMaps", "Maps")]
public sealed partial record MapRecord(
    [Key] int Id,
    [Length(2)] FrozenDictionary<Coordinate, Tile> Tiles);
```

|       | **A** | **B**               | **C**               | **D**            | **E**               | **F**               | **G**            |
|-------|-------|---------------------|---------------------|------------------|---------------------|---------------------|------------------|
| **1** | Id    | Tiles[0].Position.X | Tiles[0].Position.Y | Tiles[0].Terrain | Tiles[1].Position.X | Tiles[1].Position.Y | Tiles[1].Terrain |
| **2** | 1     | 0                   | 0                   | Grass            | 0                   | 1                   | Water            |

```csharp
var map = tables.MapTable.Get(1);
var tile = map.Tiles[new Coordinate(0, 1)];
Console.WriteLine(tile.Terrain);    // Water
```

키로 쓰는 레코드 안에 컬렉션 파라미터가 있으면 값이 같은 레코드를 새로 만들어도 찾지 못합니다. C# 의 레코드가 컬렉션 파라미터를 같은 객체인지로 비교하기 때문입니다. 그 레코드에 `Equals` 와 `GetHashCode` 를 선언하면 찾을 수 있습니다. [컬렉션이 있는 레코드로 찾을 때](#컬렉션이-있는-레코드로-찾을-때) 에서 설명합니다.

## 원소의 개수

여러 셀에 나누어 적는 컬렉션은 시트의 헤더가 컬럼의 개수를 정합니다. 헤더가 셋이면 모든 행의 원소가 셋입니다. 시트에 둘 수 있는 컬럼의 개수는 [`[Length]`](../attributes/Length.md) 로 정합니다. 파라미터 이름이 `Tags` 이면 다음과 같습니다.

|선언|시트에 둘 수 있는 컬럼|
|-|-|
|`[Length(3)]`|`Tags[0]` 부터 `Tags[2]` 까지 정확히 셋|
|`[Length(1, 3)]`|하나에서 셋|
|`[Length]` 없음|하나 이상. `Tags[0]` 은 꼭 있어야 합니다|

- 컬럼이 없어도 되는 컬렉션은 `[Length(0, 3)]` 처럼 최소를 0 으로 선언합니다.
- 선언한 개수를 넘는 컬럼이 시트에 있으면 추출과 로드가 실패합니다.
- 최소와 최대가 같은 `[Length(3, 3)]` 은 오류입니다. `[Length(3)]` 으로 적습니다.

표준 헤더 생성기가 만드는 헤더의 개수는 [컬렉션의 개수와 헤더](../../guide-common/standard-header.md#컬렉션의-개수와-헤더) 에서 설명합니다.

## 세 타입에 공통인 규칙

- 단일 값과 강타입 래퍼 원소는 `ImmutableArray<int?>` 처럼 nullable 일 수 있습니다. 중첩 레코드 원소는 nullable 일 수 없습니다.
- 컬렉션의 원소로 컬렉션을 둘 수 없습니다. 중첩 레코드의 파라미터로는 컬렉션을 둘 수 있습니다.
- 컬렉션 파라미터에 붙인 `[Range]`, `[RegularExpression]`, `[NullString]`, `[ForeignKey]` 같은 Attribute 는 원소마다 적용됩니다. 붙이는 조건은 각 Attribute 문서에서 설명합니다.
- `ImmutableArray<T>` 는 `System.Collections.Immutable` 에, `FrozenSet<T>` 와 `FrozenDictionary<TKey, TValue>` 는 `System.Collections.Frozen` 에 있습니다.

## 컬렉션이 있는 레코드로 찾을 때

C# 의 레코드는 컬렉션 파라미터를 내용이 아니라 같은 객체인지로 비교합니다. 그래서 컬렉션 파라미터가 있는 레코드를 원소나 키로 쓰면 값이 같은 레코드를 새로 만들어 `Contains` 나 `TryGetValue` 로 찾아도 찾지 못합니다. .NET 문서의 [참조 형식 멤버가 있는 레코드](https://learn.microsoft.com/ko-kr/dotnet/csharp/programming-guide/statements-expressions-operators/how-to-define-value-equality-for-a-type#records-with-reference-type-members) 에서 설명합니다.

값으로 찾으려면 둘 중 하나를 합니다.

- 컬렉션의 원소를 파라미터로 나열합니다. 길이가 정해진 컬렉션은 원소마다 파라미터 하나로 선언합니다. 정류장이 항상 둘이면 이렇게 고칩니다.

  ```diff
  -public sealed record Route(int Id, [Length(2)] ImmutableArray<int> Stops);
  +public sealed record Route(int Id, int FirstStop, int SecondStop);
  ```

- 혹은 그 레코드에 `Equals` 와 `GetHashCode` 를 선언합니다. 선언하면 한 행에 같은 원소나 키를 두 번 적었는지도 그 `Equals` 로 검사합니다. .NET 문서의 [값 같음](https://learn.microsoft.com/ko-kr/dotnet/csharp/language-reference/builtin-types/record#value-equality) 에서 설명합니다.

```csharp
public sealed record Route(int Id, [Length(2)] ImmutableArray<int> Stops)
{
    public bool Equals(Route? other)
    {
        return other is not null && Id == other.Id && Stops.SequenceEqual(other.Stops);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Id, Stops.Length);
    }
}
```

한 행에 같은 원소나 키를 두 번 적으면 로드가 실패하고 예외의 문구에 겹친 값이 파라미터 순서대로 나옵니다. 컬렉션 파라미터의 값은 대괄호로 묶어 값 하나로 적습니다. `Route` 를 키로 쓰는 `Fares` 컬럼에 `Id` 가 `1` 이고 `Stops` 가 `10`, `20` 인 키를 두 번 적으면 문구는 이렇습니다.

```
'Fares' 컬럼에 '1', '[10, 20]' 키가 중복되어 있습니다.
```

## 유니티에서

`ImmutableArray`, `FrozenSet`, `FrozenDictionary` 는 유니티에 넣는 `System.Collections.Immutable.dll` 에 들어 있습니다. 넣는 방법은 유니티 버전에 따라 [Unity 6.0 이상에 Sdp 넣기](../../guide-code/06a-unity-setup-6.md#의존-dll-넣기) 나 [Unity 6.0 미만에 Sdp 넣기](../../guide-code/06b-unity-setup-before-6.md#의존-dll-넣기) 에서 설명합니다.

## 함께 읽을 것

- 데이터 작업자가 값을 여러 개 담는 컬럼을 적는 방법은 [시트 작성](../../guide-data/01-sheet.md#값을-여러-개-담는-컬럼) 에서 설명합니다.
- 헤더를 만드는 규칙과 표준 헤더 생성기는 [표준 헤더 생성과 사용](../../guide-common/standard-header.md) 에서 설명합니다.
- 원소로 쓰는 레코드는 [중첩 레코드](./nested-records.md) 에서 설명합니다.
- 프로젝트를 빌드할 때 나는 `SDP` 오류의 뜻과 고치는 방법은 [진단 코드](../diagnostics.md) 에서 설명합니다.

---

[목차](../../README.md)

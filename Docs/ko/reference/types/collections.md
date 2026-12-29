# 컬렉션

한 행에 같은 종류의 값을 여러 개 담는 파라미터의 타입입니다. 값은 여러 셀에 나누어 적거나 한 셀에 구분자로 이어 적습니다.

## 지원하는 타입

|C# 타입|원소|한 셀에 이어 적기|
|-|-|-|
|`ImmutableArray<T>`|<ul><li>[단일 값](./single-values.md)</li><li>[강타입 래퍼](./strongly-typed-wrappers.md)</li><li>[중첩 레코드](./nested-records.md)</li></ul>|원소가 단일 값이나 강타입 래퍼일 때 할 수 있습니다|
|`FrozenSet<T>`|`ImmutableArray<T>` 와 같습니다. 같은 원소를 두 번 적으면 오류입니다|원소가 단일 값이나 강타입 래퍼일 때 할 수 있습니다|
|`FrozenDictionary<TKey, TValue>`|값은 `[Key]` 를 붙인 파라미터가 하나 있는 중첩 레코드입니다|할 수 없습니다|

- 세 타입 말고는 컬렉션으로 읽지 않습니다. `List<T>` 나 배열로 선언하면 프로젝트 빌드가 오류로 멈춥니다.
- 컬렉션은 nullable 일 수 없습니다. `ImmutableArray<int>?` 는 오류입니다. 단일 값과 강타입 래퍼 원소는 nullable 일 수 있습니다. 중첩 레코드 원소는 nullable 일 수 없습니다.
- 컬렉션의 원소로 컬렉션을 둘 수 없습니다. 중첩 레코드의 파라미터로는 컬렉션을 둘 수 있습니다.
- `ImmutableArray<T>` 는 `System.Collections.Immutable` 에, `FrozenSet<T>` 와 `FrozenDictionary<TKey, TValue>` 는 `System.Collections.Frozen` 에 있습니다.

## 여러 셀에 나누어 적기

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

|원소|헤더|
|-|-|
|단일 값|`Tags[0]`, `Tags[1]`|
|강타입 래퍼|`ItemIds[0]`, `ItemIds[1]`|
|중첩 레코드|`Drops[0].ItemId`, `Drops[0].Rate`, `Drops[1].ItemId`, `Drops[1].Rate`|

- 번호는 0 부터 빠짐없이 이어져야 합니다.
- 컬럼의 개수는 시트의 헤더가 정합니다. 헤더가 셋이면 모든 행의 원소가 셋입니다.
- 개수는 [`[Length]`](../attributes/Length.md) 로 정합니다.

|선언|시트에 둘 수 있는 컬럼|
|-|-|
|`[Length(3)]`|`[0]` 부터 `[2]` 까지 정확히 셋|
|`[Length(1, 3)]`|하나에서 셋|
|`[Length]` 없음|하나 이상. `[0]` 은 꼭 있어야 합니다|

- 컬럼이 없어도 되는 컬렉션은 `[Length(0, 3)]` 처럼 최소를 0 으로 선언합니다.
- 선언한 개수를 넘는 컬럼이 시트에 있으면 추출과 로드가 실패합니다.
- 최소와 최대가 같은 `[Length(3, 3)]` 은 오류입니다. `[Length(3)]` 으로 적습니다.

표준 헤더 생성기가 만드는 헤더의 개수는 [컬렉션의 개수와 헤더](../../guide-common/standard-header.md#컬렉션의-개수와-헤더) 에서 설명합니다.

## 한 셀에 이어 적기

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

- 구분자를 생략하면 `,` 입니다. `[SingleColumnCollection(" / ")]` 처럼 여러 글자도 됩니다.
- 원소 앞뒤의 공백은 원소에 들어가지 않습니다.
- 셀이 비어 있으면 원소가 0개입니다.
- `[Length]` 를 함께 붙이면 셀에 적은 원소의 개수를 검사합니다. 붙이지 않으면 개수를 검사하지 않습니다.
- 원소는 단일 값이나 강타입 래퍼여야 합니다. 중첩 레코드는 한 셀에 이어 적을 수 없습니다.
- `FrozenDictionary` 에는 붙일 수 없습니다.

## 원소에 적용되는 Attribute

컬렉션 파라미터에 붙인 다음 Attribute 는 원소마다 적용됩니다.

|Attribute|조건|
|-|-|
|`[Range]`, `[RegularExpression]`|원소가 그 Attribute 를 붙일 수 있는 단일 값일 때|
|`[DateTimeFormat]`, `[TimeSpanFormat]`|원소가 날짜와 시간 타입일 때. 이때는 꼭 붙입니다|
|`[NullString]`|원소가 nullable 일 때. 이때는 꼭 붙입니다. `FrozenDictionary` 에는 붙일 수 없습니다|
|`[ForeignKey]`, `[SwitchForeignKey]`|[컬렉션 컬럼](../../guide-code/02-foreign-keys.md#컬렉션-컬럼) 에서 설명합니다|

```csharp
[Length(2)][NullString("-")] ImmutableArray<int?> BonusValues,
[SingleColumnCollection(",")][Range(1, 99)] FrozenSet<int> UnlockLevels
```

원소가 nullable 이고 표시가 빈 셀(`[NullString("")]`)인 한 셀 컬렉션은 빈 셀을 원소 0개가 아니라 `null` 원소 하나로 읽습니다.

## FrozenDictionary

`FrozenDictionary<TKey, TValue>` 는 중첩 레코드의 컬렉션을 키로 찾을 수 있게 만든 것입니다. 헤더는 중첩 레코드의 컬렉션과 같습니다.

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

- 값 레코드에는 `[Key]` 를 붙인 파라미터가 정확히 하나 있어야 합니다. 그 파라미터의 값이 Dictionary 의 키가 됩니다.
- `TKey` 는 그 파라미터의 타입과 같아야 합니다.
- `TKey` 와 `TValue` 는 nullable 일 수 없습니다.
- 한 행에 같은 키를 두 번 적으면 오류입니다.

## 컬렉션이 있는 레코드로 찾을 때

`ImmutableArray`, `FrozenSet` 의 원소나 `FrozenDictionary` 의 키가 컬렉션 파라미터가 있는 레코드이면 값이 같은 레코드를 새로 만들어 `Contains` 나 `TryGetValue` 로 찾아도 찾아지지 않습니다. C# 의 레코드는 컬렉션 파라미터를 내용이 아니라 같은 객체인지로 비교하기 때문입니다. .NET 문서의 [참조 형식 멤버가 있는 레코드](https://learn.microsoft.com/ko-kr/dotnet/csharp/programming-guide/statements-expressions-operators/how-to-define-value-equality-for-a-type#records-with-reference-type-members) 에서 설명합니다.

값으로 찾으려면 둘 중 하나를 합니다.

- 컬렉션을 펼칩니다. 길이가 정해진 컬렉션은 원소마다 파라미터 하나로 선언합니다. 정류장이 항상 둘이면 `ImmutableArray<int> Stops` 대신 `int FirstStop, int SecondStop` 으로 적습니다.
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

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0004`|지원하지 않는 컬렉션 타입이나 원소 타입을 선언했을 때. nullable 원소에 `[NullString]` 이 없을 때|
|`SDP0008`|컬렉션을 nullable 로 선언했을 때|
|`SDP0009`|`FrozenDictionary` 에 `[SingleColumnCollection]` 을 붙였을 때|
|`SDP0014`|`[Length]` 에 적은 개수(범위라면 최대 개수)가 1 보다 작을 때|
|`SDP0015`|`[Length]` 의 최소 개수가 최대 개수보다 클 때|
|`SDP0016`|컬렉션이 아닌 파라미터에 `[Length]` 나 `[SingleColumnCollection]` 을 붙였을 때. 원소의 타입에 붙일 수 없는 Attribute 를 붙였을 때|
|`SDP0017`|`FrozenDictionary` 의 값 레코드에 `[Key]` 파라미터가 하나가 아닐 때|
|`SDP0018`|`FrozenDictionary` 의 키 타입이 값 레코드의 `[Key]` 파라미터 타입과 다를 때|
|`SDP0019`|`[Length]` 의 최소 개수가 0 보다 작을 때|
|`SDP0034`|`[Length]` 의 최소 개수와 최대 개수가 같을 때|

## 함께 읽을 것

- 데이터 작업자가 값을 여러 개 담는 컬럼을 적는 방법은 [시트 작성](../../guide-data/01-sheet.md#값을-여러-개-담는-컬럼) 에서 설명합니다.
- 헤더를 만드는 규칙과 표준 헤더 생성기는 [표준 헤더 생성과 사용](../../guide-common/standard-header.md) 에서 설명합니다.
- 원소로 쓰는 레코드는 [중첩 레코드](./nested-records.md) 에서 설명합니다.
- 각 진단의 뜻과 고치는 방법은 [진단 코드](../diagnostics.md) 에서 설명합니다.

---

[목차](../../README.md)

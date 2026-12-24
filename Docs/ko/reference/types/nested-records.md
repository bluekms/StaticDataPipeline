# 중첩 레코드

**중첩 레코드** 는 레코드의 파라미터 타입으로 쓰는 레코드입니다. 좌표의 `X` 와 `Y` 처럼 늘 함께 다니는 컬럼 여러 개를 하나로 묶습니다. 시트에는 컬럼을 나누어 적고 헤더의 `.` 으로 어느 묶음의 컬럼인지 표현합니다.

## 선언

```csharp
public sealed record Position(
    int X,
    int Y);

[StaticDataRecord("GameItems", "Monsters")]
public sealed partial record MonsterRecord(
    [Key] int Id,
    string Name,
    Position Spawn);
```

|       | **A** | **B**  | **C**   | **D**   |
|-------|-------|--------|---------|---------|
| **1** | Id    | Name   | Spawn.X | Spawn.Y |
| **2** | 1     | Slime  | 10      | 20      |
| **3** | 2     | Goblin | 35      | 8       |

```csharp
var slime = tables.MonsterTable.Get(1);
Console.WriteLine(slime.Spawn.X);
```

- 중첩 레코드는 파라미터를 괄호 안에 적은 record 로 선언합니다.
- `[StaticDataRecord]` 는 붙이지 않습니다. 시트는 바깥 레코드의 것 하나입니다.
- `[Ignore]` 를 붙이지 않은 파라미터가 하나 이상 있어야 합니다.
- 파라미터가 하나이고 그 타입이 단일 값이면 [강타입 래퍼](./strongly-typed-wrappers.md) 로 읽습니다. 헤더와 규칙이 다릅니다.
- 추출기와 표준 헤더 생성기는 `--record-path` 로 넘긴 폴더의 `.cs` 파일에서 중첩 레코드의 선언을 찾습니다. 중첩 레코드도 그 폴더 안에 선언합니다.

## 헤더

헤더는 바깥 파라미터의 이름과 안쪽 파라미터의 이름을 `.` 으로 이어 붙입니다.

|선언|헤더|
|-|-|
|`Position Spawn`|`Spawn.X`, `Spawn.Y`|
|중첩 레코드 안의 중첩 레코드. `Area(Position Min, Position Max)` 타입의 `Area Area`|`Area.Min.X`, `Area.Min.Y`, `Area.Max.X`, `Area.Max.Y`|
|중첩 레코드 안의 컬렉션. `Stats(int Id, [Length(2)] ImmutableArray<int> Values)` 타입의 `Stats Data`|`Data.Id`, `Data.Values[0]`, `Data.Values[1]`|
|`[ColumnName]` 을 붙인 파라미터|`[ColumnName]` 에 적은 이름을 씁니다. `Stats([ColumnName("Spd")] float Speed, int Power)` 타입의 `Stats Stats` 는 `Stats.Spd`, `Stats.Power` 입니다|

헤더가 길어지면 손으로 적지 않고 [표준 헤더 생성기](../../guide-common/standard-header.md) 로 만듭니다.

## 컬렉션 안의 중첩 레코드

여러 셀에 나누어 적는 [컬렉션](./collections.md) 의 원소로 중첩 레코드를 쓸 수 있습니다. 헤더는 번호 뒤에 `.` 으로 이어집니다.

```csharp
public sealed record Drop(
    [ForeignKey("ItemTable", "Id")] int ItemId,
    int Rate);

[StaticDataRecord("GameItems", "Monsters")]
public sealed partial record MonsterRecord(
    [Key] int Id,
    string Name,
    [Length(3)] ImmutableArray<Drop> Drops);
```

|컬렉션|헤더|
|-|-|
|`ImmutableArray<Drop>`, `FrozenSet<Drop>`|`Drops[0].ItemId`, `Drops[0].Rate`, `Drops[1].ItemId`, `Drops[1].Rate`|
|`FrozenDictionary<TKey, TValue>`|위와 같습니다. 값 레코드에 `[Key]` 를 붙인 파라미터가 하나 있어야 합니다|

- 한 셀에 이어 적는 컬렉션(`[SingleColumnCollection]`)의 원소로는 쓸 수 없습니다.
- `FrozenSet` 은 모든 파라미터의 값이 같은 원소가 둘이면 오류입니다.

## 파라미터에 붙이는 Attribute

중첩 레코드의 파라미터에는 `[StaticDataRecord]` 를 붙인 레코드의 파라미터와 같은 방법으로 Attribute 를 붙입니다.

|Attribute|중첩 레코드의 파라미터에서|
|-|-|
|`[ColumnName]`|헤더에서 그 파라미터의 이름을 바꿉니다|
|`[Range]`, `[RegularExpression]`, `[DateTimeFormat]`, `[TimeSpanFormat]`|그 셀의 값을 검사합니다|
|`[NullString]`|안쪽 파라미터를 nullable 로 선언했을 때 붙입니다|
|`[Length]`, `[SingleColumnCollection]`|안쪽 파라미터가 컬렉션일 때 붙입니다|
|`[ForeignKey]`, `[SwitchForeignKey]`|셀마다 검사합니다. [중첩 레코드의 파라미터](../../guide-code/02-foreign-keys.md#중첩-레코드의-파라미터) 에서 설명합니다|
|`[Key]`|`FrozenDictionary` 의 값 레코드에서 키가 될 파라미터에 붙입니다|
|`[Ignore]`|그 파라미터를 시트에서 읽지 않습니다|

중첩 레코드 타입으로 선언한 바깥 파라미터에는 다음 규칙이 있습니다.

- `[Range]` 와 `[RegularExpression]` 은 붙일 수 없습니다. 안쪽 파라미터에 붙입니다.
- 중첩 레코드는 nullable 로 선언할 수 없습니다. `Position?` 은 오류입니다. 값이 없을 수 있는 것은 안쪽 파라미터에서 선언합니다. 강타입 래퍼만 `ItemId?` 로 선언할 수 있습니다.
- `[Key]` 를 붙일 수 있습니다. 이때는 안쪽 파라미터의 값을 모두 합친 것이 키입니다. 키로 쓰는 레코드 안에 컬렉션 파라미터가 있을 때는 [컬렉션이 있는 레코드로 찾을 때](./collections.md#컬렉션이-있는-레코드로-찾을-때) 에서 설명합니다.

```csharp
public sealed record Slot(
    int Day,
    int Period);

[StaticDataRecord("School", "Timetable")]
public sealed partial record TimetableRecord(
    [Key] Slot Slot,
    string Subject);

public partial class TimetableTable : StaticDataTable<TimetableRecord>;
```

```csharp
var lesson = tables.TimetableTable.Get(new Slot(1, 2));
```

이 시트의 헤더는 `Slot.Day`, `Slot.Period`, `Subject` 입니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0033`|파라미터 타입으로 쓴 레코드에 `[Ignore]` 가 아닌 파라미터가 없을 때|
|`SDP0004`|중첩 레코드를 nullable 로 선언했을 때. 중첩 레코드 안에 지원하지 않는 타입의 파라미터가 있을 때. 중첩 레코드 타입의 파라미터에 `[Range("min", "max")]` 형태를 붙였을 때|
|`SDP0016`|중첩 레코드 타입의 파라미터에 `[Range]`, `[RegularExpression]`, `[NullString]` 을 붙였을 때|
|`SDP0017`|`FrozenDictionary` 의 값 레코드에 `[Key]` 파라미터가 하나가 아닐 때|

## 함께 읽을 것

- 묶음이 되풀이되는 시트의 헤더를 만드는 방법은 [표준 헤더 생성과 사용](../../guide-common/standard-header.md) 에서 설명합니다.
- 중첩 레코드를 원소로 쓰는 컬렉션은 [컬렉션](./collections.md) 에서 설명합니다.
- 강타입 래퍼는 [강타입 래퍼와 enum 키](./strongly-typed-wrappers.md) 에서 설명합니다.
- 각 진단의 뜻과 고치는 방법은 [진단 코드](../diagnostics.md) 에서 설명합니다.

---

[목차](../../README.md)

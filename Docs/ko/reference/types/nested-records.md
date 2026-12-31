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

- `[Ignore]` 를 붙이지 않은 파라미터가 하나 이상 있어야 합니다.
- 파라미터가 하나이고 그 타입이 단일 값이면 [강타입 래퍼](./strongly-typed-wrappers.md) 로 읽습니다. 헤더와 규칙이 다릅니다.
- 중첩 레코드는 nullable 로 선언할 수 없습니다. `Position?` 은 오류입니다. 값이 없을 수 있는 것은 안쪽 파라미터에서 선언합니다. 강타입 래퍼만 `ItemId?` 로 선언할 수 있습니다.
- 추출기와 표준 헤더 생성기는 `--record-path` 로 넘긴 폴더의 `.cs` 파일에서 중첩 레코드의 선언을 찾습니다. 중첩 레코드도 그 폴더 안에 선언합니다.

## 중첩 레코드 안의 중첩 레코드와 컬렉션

중첩 레코드의 파라미터로 중첩 레코드나 컬렉션을 둘 수 있습니다. 헤더는 바깥 파라미터의 이름부터 안쪽 파라미터의 이름까지 `.` 으로 이어 붙입니다.

```csharp
public sealed record Area(
    Position Min,
    Position Max);

public sealed record Stats(
    int Id,
    [Length(2)] ImmutableArray<int> Values);

[StaticDataRecord("GameItems", "Zones")]
public sealed partial record ZoneRecord(
    [Key] int Id,
    Area Area,
    Stats Data);
```

|       | **A** | **B**      | **C**      | **D**      | **E**      | **F**   | **G**          | **H**          |
|-------|-------|------------|------------|------------|------------|---------|----------------|----------------|
| **1** | Id    | Area.Min.X | Area.Min.Y | Area.Max.X | Area.Max.Y | Data.Id | Data.Values[0] | Data.Values[1] |
| **2** | 1     | 0          | 0          | 100        | 50         | 7       | 3              | 5              |

- `[ColumnName]` 을 붙인 파라미터는 `[ColumnName]` 에 적은 이름을 씁니다. `Stats([ColumnName("Spd")] float Speed, int Power)` 타입의 `Stats Stats` 는 `Stats.Spd`, `Stats.Power` 입니다.

## 컬렉션 안의 중첩 레코드

여러 셀에 나누어 적는 [컬렉션](./collections.md) 의 원소로 중첩 레코드를 쓸 수 있습니다. 헤더는 번호 뒤에 `.` 으로 이어집니다. 한 셀에 이어 적는 컬렉션(`[SingleColumnCollection]`)의 원소로는 쓸 수 없습니다.

### ImmutableArray

```csharp
public sealed record Drop(
    int ItemId,
    int Rate);

[StaticDataRecord("GameItems", "Monsters")]
public sealed partial record MonsterRecord(
    [Key] int Id,
    string Name,
    [Length(2)] ImmutableArray<Drop> Drops);
```

|       | **A** | **B**  | **C**           | **D**         | **E**           | **F**         |
|-------|-------|--------|-----------------|---------------|-----------------|---------------|
| **1** | Id    | Name   | Drops[0].ItemId | Drops[0].Rate | Drops[1].ItemId | Drops[1].Rate |
| **2** | 1     | Slime  | 10001           | 50            | 10002           | 10            |
| **3** | 2     | Goblin | 10003           | 30            | 10004           | 5             |

### FrozenSet

`Drops` 의 타입만 바꿉니다. 헤더는 `ImmutableArray<Drop>` 과 같습니다.

```csharp
[StaticDataRecord("GameItems", "Monsters")]
public sealed partial record MonsterRecord(
    [Key] int Id,
    string Name,
    [Length(2)] FrozenSet<Drop> Drops);
```

|       | **A** | **B**  | **C**           | **D**         | **E**           | **F**         |
|-------|-------|--------|-----------------|---------------|-----------------|---------------|
| **1** | Id    | Name   | Drops[0].ItemId | Drops[0].Rate | Drops[1].ItemId | Drops[1].Rate |
| **2** | 1     | Slime  | 10001           | 50            | 10002           | 10            |
| **3** | 2     | Goblin | 10001           | 50            | 10001           | 30            |

- 모든 파라미터의 값이 같은 원소가 둘이면 추출과 로드가 실패합니다.
- 3행의 두 원소는 `ItemId` 가 같지만 `Rate` 가 달라 서로 다른 원소입니다.

### FrozenDictionary

값으로 쓰는 중첩 레코드에는 `[Key]` 를 붙인 파라미터가 하나 있어야 합니다. `Drop` 의 `ItemId` 에 `[Key]` 를 붙인 예입니다. 헤더는 같습니다.

```csharp
public sealed record Drop(
    [Key] int ItemId,
    int Rate);

[StaticDataRecord("GameItems", "Monsters")]
public sealed partial record MonsterRecord(
    [Key] int Id,
    string Name,
    [Length(2)] FrozenDictionary<int, Drop> Drops);
```

|       | **A** | **B**  | **C**           | **D**         | **E**           | **F**         |
|-------|-------|--------|-----------------|---------------|-----------------|---------------|
| **1** | Id    | Name   | Drops[0].ItemId | Drops[0].Rate | Drops[1].ItemId | Drops[1].Rate |
| **2** | 1     | Slime  | 10001           | 50            | 10002           | 10            |
| **3** | 2     | Goblin | 10001           | 30            | 10003           | 5             |

```csharp
var slime = tables.MonsterTable.Get(1);
Console.WriteLine(slime.Drops[10002].Rate);    // 10
```

- 한 행에 같은 키를 두 번 적으면 추출과 로드가 실패합니다. `Rate` 가 달라도 마찬가지입니다.

## 헤더가 길어질 때

중첩 레코드를 겹쳐 쓰거나 컬렉션의 원소로 쓰면 헤더가 금방 길어집니다. 앞의 `ZoneRecord` 는 파라미터가 셋이지만 헤더의 컬럼은 여덟 개입니다. 이런 헤더는 [표준 헤더 생성기](../../guide-common/standard-header.md) 로 만들기를 권합니다. 레코드 선언에서 헤더를 만들어 주므로 `.` 과 번호를 하나씩 맞춰 적지 않아도 됩니다. 파라미터를 추가하거나 `[Length]` 를 바꿨을 때도 헤더를 다시 만들면 됩니다.

## 키로 쓰는 중첩 레코드

중첩 레코드 타입으로 선언한 파라미터에 `[Key]` 를 붙일 수 있습니다. 이때는 안쪽 파라미터의 값을 모두 합친 것이 키입니다.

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

키로 쓰는 레코드 안에 컬렉션 파라미터가 있을 때는 [컬렉션이 있는 레코드로 찾을 때](./collections.md#컬렉션이-있는-레코드로-찾을-때) 에서 설명합니다.

## 함께 읽을 것

- 묶음이 되풀이되는 시트의 헤더를 만드는 방법은 [표준 헤더 생성과 사용](../../guide-common/standard-header.md) 에서 설명합니다.
- 중첩 레코드를 원소로 쓰는 컬렉션은 [컬렉션](./collections.md) 에서 설명합니다.
- 중첩 레코드의 파라미터에 붙인 외래 키는 [중첩 레코드의 파라미터](../../guide-code/02-foreign-keys.md#중첩-레코드의-파라미터) 에서 설명합니다.
- 강타입 래퍼는 [강타입 래퍼와 enum 키](./strongly-typed-wrappers.md) 에서 설명합니다.
- 프로젝트를 빌드할 때 나는 `SDP` 오류의 뜻과 고치는 방법은 [진단 코드](../diagnostics.md) 에서 설명합니다.

---

[목차](../../README.md)

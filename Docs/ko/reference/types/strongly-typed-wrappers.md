# 강타입 래퍼와 enum 키

**강타입 래퍼** 는 `ItemId(int Value)` 처럼 값 하나를 감싼 레코드입니다. 아이템 ID 와 퀘스트 ID 를 서로 다른 타입으로 선언하면 둘을 바꿔 쓴 코드가 컴파일되지 않습니다. ID 를 감싼 래퍼를 흔히 strongly typed ID 라고 부릅니다. 금액이나 비율처럼 ID 가 아닌 값도 감쌀 수 있습니다.

키의 타입을 enum 으로 선언하는 방법도 이 문서에서 함께 설명합니다.

## 강타입 래퍼 선언

파라미터가 하나이고 그 타입이 [단일 값](./single-values.md) 인 레코드를 선언하면 Sdp 가 강타입 래퍼로 읽습니다. 따로 붙이는 Attribute 는 없습니다.

```csharp
public readonly record struct ItemId(int Value);

[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] ItemId Id,
    string Name,
    int Price);

public partial class ItemTable : StaticDataTable<ItemRecord>;
```

|       | **A** | **B**  | **C** |
|-------|-------|--------|-------|
| **1** | Id    | Name   | Price |
| **2** | 1     | Potion | 100   |
| **3** | 2     | Sword  | 5000  |

시트는 `int` 로 선언했을 때와 같습니다. 헤더는 파라미터 이름이고 셀에는 감싼 값을 적습니다. 키로 찾을 때는 래퍼를 넘깁니다.

```csharp
var sword = tables.ItemTable.Get(new ItemId(2));
```

### 규칙

- `record struct`, `readonly record struct`, `record` 가운데 어느 것으로 선언해도 됩니다.
- 래퍼에는 `[StaticDataRecord]` 를 붙이지 않습니다.
- 래퍼가 감싸는 값은 nullable 일 수 없습니다. 값이 없을 수 있는 컬럼은 래퍼 쪽에 `?` 를 붙여 `ItemId?` 로 선언하고 `[NullString]` 을 붙입니다.
- 값의 조건은 래퍼 안쪽 파라미터에 붙입니다. `ItemId([Range(10000, 19999)] int Value)` 로 선언하면 `ItemId` 로 선언한 모든 컬럼에 적용됩니다. 래퍼 타입의 파라미터에는 `[Range]` 와 `[RegularExpression]` 을 붙일 수 없습니다.
- `[Key]`, `[NullString]`, `[ForeignKey]`, `[SwitchForeignKey]` 는 래퍼 타입으로 선언한 파라미터에 붙입니다. 래퍼 안쪽 파라미터에는 `[ForeignKey]` 와 `[SwitchForeignKey]` 를 붙일 수 없습니다.
- 헤더는 `Id` 대신 `Id.Value` 로 적어도 읽습니다. 표준 헤더 생성기는 `Id` 로 만듭니다.
- 컬렉션의 원소로도 씁니다. `ImmutableArray<ItemId>` 의 헤더는 `ItemIds[0]`, `ItemIds[1]` 입니다. `[SingleColumnCollection]` 을 붙이면 헤더는 `ItemIds` 하나이고 값을 한 셀에 `10001,10002` 로 이어 적습니다.

### 외래 키

```csharp
public readonly record struct QuestId(int Value);

[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    [Key] QuestId Id,
    string Title,
    [ForeignKey("ItemTable", "Id")] ItemId RewardItemId,
    [NullString("-")][ForeignKey("QuestTable", "Id")] QuestId? PrevQuestId);
```

|`[ForeignKey]` 를 붙인 컬럼|가리키는 컬럼|결과|
|-|-|-|
|`ItemId`|`ItemId`|가리킬 수 있습니다|
|`int`|`ItemId(int Value)`|가리킬 수 있습니다. 래퍼가 감싼 타입의 컬럼으로 가리키는 경우입니다|
|`ItemId`|`int`|타입이 달라 프로젝트 빌드가 오류로 멈춥니다|
|`QuestId`|`ItemId`|타입이 달라 프로젝트 빌드가 오류로 멈춥니다|

`QuestId?` 처럼 값이 없을 수 있는 컬럼은 값이 있는 행만 검사합니다.

## enum 키

`[Key]` 를 붙인 파라미터의 타입을 enum 으로 선언할 수 있습니다.

```csharp
public enum SkillId
{
    Fireball = 1001,
    Heal = 1002,
}

[StaticDataRecord("GameItems", "Skills")]
public sealed partial record SkillRecord(
    [Key] SkillId Id,
    string Name);

public partial class SkillTable : StaticDataTable<SkillRecord>;
```

```csharp
var heal = tables.SkillTable.Get(SkillId.Heal);
```

`[Key]` 를 붙인 enum 컬럼의 셀에는 멤버 이름과 숫자를 모두 적을 수 있습니다.

|셀에 적은 값|읽은 결과|
|-|-|
|`Heal`|`SkillId.Heal`|
|`1002`|`SkillId.Heal`|
|`1003`|`(SkillId)1003`. 멤버로 선언하지 않은 숫자는 그 숫자를 enum 타입으로 바꾼 값이 됩니다|

멤버로 선언하지 않은 숫자의 행은 숫자를 enum 타입으로 바꿔 찾습니다. 이 값은 `ToString()` 이 `1003` 이고 `Enum.IsDefined` 가 `false` 입니다.

```csharp
var unnamed = tables.SkillTable.Get((SkillId)1003);
```

- 숫자는 enum 의 기반 타입으로 읽습니다. `enum SkillId : byte` 로 선언했다면 `byte` 의 범위를 벗어난 숫자는 오류입니다.
- 멤버 이름은 대소문자까지 같아야 합니다.
- 앞뒤에 공백이 있는 셀은 멤버 이름이든 숫자든 오류입니다.
- 키로 쓰는 enum 은 `Fireball = 1001` 처럼 멤버마다 값을 적어야 합니다. 값을 적지 않으면 멤버를 추가하거나 순서를 바꿀 때 숫자가 바뀌어 시트에 적은 숫자가 다른 멤버를 가리키게 됩니다. 값이 없는 멤버가 있으면 프로젝트 빌드가 `SDP0037` 오류로 멈춥니다.
- 키로 쓰는 enum 은 레코드와 같은 어셈블리에 선언합니다. 다른 어셈블리에 선언한 enum 은 멤버에 값을 적었는지 확인할 수 없어 `SDP0037` 이 나지 않습니다.
- 멤버를 하나도 선언하지 않은 enum 도 키로 쓸 수 있습니다. `enum SkillId : long { }` 로 선언하면 셀에는 `long` 범위의 숫자만 적습니다.

### 컬럼마다 적을 수 있는 값

숫자를 받는 것은 키 컬럼과 enum 키를 가리키는 외래 키 컬럼입니다. 그 밖의 enum 컬럼에는 멤버 이름만 적습니다.

![enum 타입의 셀에 숫자를 적을 수 있는지 정하는 순서. 컬럼이 키이면 멤버 이름과 숫자를 모두 적을 수 있고 멤버로 선언하지 않은 숫자도 적을 수 있습니다. enum 을 감싼 강타입 래퍼 키도 같습니다. 키가 아니어도 enum 키를 가리키는 외래 키 컬럼이면 멤버 이름과 숫자를 모두 적을 수 있고 그 값이 가리키는 컬럼에 있는지는 로드할 때 검사합니다. 둘 다 아니면 멤버 이름만 적을 수 있습니다.](./images/enum-cell-number-flow.svg)

- `SkillId?` 로 선언한 컬럼과 컬렉션의 원소도 같은 규칙입니다.
- 집합의 원소나 딕셔너리의 키에 `Heal` 과 `1002` 를 함께 적으면 같은 값이므로 중복 오류입니다.
- 한 enum 을 어떤 레코드는 키로 쓰고 다른 레코드는 키가 아닌 컬럼으로 써도 됩니다. 키가 아닌 쪽에는 멤버 이름만 적습니다.
- enum 을 감싼 강타입 래퍼는 감싼 enum 과 같은 규칙으로 읽습니다. 래퍼 타입의 컬럼이 키이면 숫자를 받고 키가 아니면 멤버 이름만 받습니다. 키로 쓰면 감싼 enum 의 멤버마다 값을 적어야 하는 것도 같습니다.
- `[Key] Slot Id` 의 `Slot(int Index, SkillId Skill)` 처럼 `[Key]` 를 붙인 중첩 레코드 안의 enum 컬럼은 키가 아닌 컬럼과 같아 멤버 이름만 적습니다.

### 외래 키

키가 enum 인 테이블은 같은 enum 타입의 컬럼, enum 의 기반 타입과 같은 숫자 컬럼, `string` 컬럼으로 가리킬 수 있습니다. 외래 키 컬럼의 셀은 가리키는 컬럼의 셀과 같은 규칙으로 읽습니다. 키를 가리키는 컬럼에는 키 컬럼처럼 멤버 이름과 숫자를 모두 적고, 키가 아닌 enum 컬럼을 가리키는 컬럼에는 멤버 이름만 적습니다. 컬럼의 타입마다 셀에 적는 값과 이 규칙의 예외는 [키가 enum 인 테이블을 가리킬 때](../../guide-code/02-foreign-keys.md#키가-enum-인-테이블을-가리킬-때) 에서 설명합니다.

## 관련 진단

|코드|나오는 때|
|-|-|
|`SDP0021`|강타입 래퍼가 감싸는 값을 nullable 로 선언했을 때|
|`SDP0022`|`[Key]` 를 붙인 파라미터를 nullable 로 선언했을 때|
|`SDP0037`|`[Key]` 를 붙인 파라미터의 enum 에 값이 없는 멤버가 있을 때. 강타입 래퍼가 감싼 enum 도 해당합니다|
|`SDP0016`|래퍼 타입의 파라미터에 `[Range]` 처럼 붙일 수 없는 Attribute 를 붙였을 때|
|`SDP0004`|`ItemId?` 로 선언하고 `[NullString]` 을 붙이지 않았을 때. 래퍼 타입의 파라미터에 `[Range("min", "max")]` 형태를 붙였을 때|
|`SDP0211`|외래 키 컬럼의 타입이 가리키는 컬럼의 타입과 맞지 않을 때|
|`SDP0229`|래퍼 안쪽 파라미터에 `[ForeignKey]` 나 `[SwitchForeignKey]` 를 붙였을 때|
|`SDP0233`|숫자 컬럼의 외래 키가 가리키는 enum 컬럼에 값이 없는 멤버가 있을 때|

## 함께 읽을 것

- 키로 찾는 방법은 [레코드와 테이블 추가](../../guide-code/01-record-and-table.md#키로-찾기) 에서 설명합니다.
- 외래 키가 가리킬 수 있는 대상의 조건은 [테이블 사이의 참조 검증](../../guide-code/02-foreign-keys.md#foreignkey-선언) 에서 설명합니다.
- 래퍼가 감쌀 수 있는 타입은 [단일 값](./single-values.md) 에서 설명합니다.
- 파라미터가 둘 이상인 레코드는 [중첩 레코드](./nested-records.md) 에서 설명합니다.
- 각 진단의 뜻과 고치는 방법은 [진단 코드](../diagnostics.md) 에서 설명합니다.

---

[목차](../../README.md)

# 강타입 래퍼와 enum 키

**강타입 래퍼** 는 `ItemId(int Value)` 처럼 값 하나를 감싼 레코드입니다. ID 를 감싼 래퍼를 흔히 strongly typed ID 라고 부릅니다. Sdp 의 코드에는 타입 브랜딩(type branding) 이라는 이름으로 나옵니다.

키의 타입을 enum 으로 선언하는 방법도 이 문서에서 함께 설명합니다.

## 왜 쓰는가

ID 를 모두 `int` 로 선언하면 아이템 ID 자리에 퀘스트 ID 를 넣은 코드도 컴파일됩니다.

```csharp
var item = tables.ItemTable.Get(quest.Id);
```

번호가 같은 아이템이 있으면 오류도 나지 않습니다. 엉뚱한 아이템을 찾은 채로 실행됩니다.

아이템 ID 와 퀘스트 ID 를 서로 다른 타입으로 선언하면 이 코드는 컴파일되지 않습니다. 실수가 실행하기 전에 드러납니다. 강타입 래퍼와 enum 키는 ID 마다 타입을 따로 선언하는 두 가지 방법입니다.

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

|하려는 것|선언|
|-|-|
|외래 키|`[ForeignKey("ItemTable", "Id")] ItemId RewardItemId`|
|값이 없을 수 있는 컬럼|`[NullString("-")] ItemId? UpgradeItemId`|
|값의 조건|`ItemId([Range(10000, 19999)] int Value)`|
|컬렉션의 원소|<ul><li>`ImmutableArray<ItemId> ItemIds`</li><li>`[SingleColumnCollection(",")] ImmutableArray<ItemId> ItemIds`</li></ul>|

- 래퍼 안쪽에 붙인 조건은 그 래퍼로 선언한 모든 컬럼에 적용됩니다.
- `[ForeignKey]` 를 래퍼 안쪽에 붙이거나, 래퍼가 감싼 값을 `int?` 로 선언하거나, `[Range]` 를 래퍼 타입의 파라미터에 붙이면 프로젝트 빌드가 오류로 멈춥니다.
- `ImmutableArray<ItemId> ItemIds` 의 헤더는 `ItemIds[0]`, `ItemIds[1]` 입니다. `[SingleColumnCollection]` 을 붙이면 헤더는 `ItemIds` 하나이고 값을 한 셀에 `10001,10002` 로 이어 적습니다.
- 헤더는 `Id` 대신 `Id.Value` 로 적어도 됩니다. 표준 헤더 생성기는 `Id` 로 만듭니다.
- `record struct`, `readonly record struct`, `record` 가운데 어느 것으로 선언해도 됩니다.

### 래퍼 컬럼을 가리키는 외래 키

타입이 `ItemId(int Value)` 인 컬럼은 `ItemId` 컬럼으로 가리킵니다. `[ForeignKey("ItemTable", "Id")] int RewardItemId` 처럼 래퍼가 감싼 타입의 컬럼으로도 가리킬 수 있습니다. 다른 래퍼의 컬럼이나 `long` 컬럼으로는 가리킬 수 없습니다. 타입마다 가능한지는 [`[ForeignKey]`](../attributes/ForeignKey.md#대상이-강타입-래퍼일-때) 의 표에 있습니다.

## enum 키

`[Key]` 를 붙인 파라미터의 타입을 enum 으로 선언할 수 있습니다. `None` 만 선언한 enum 을 ID 의 타입으로 쓰는 예입니다.

```csharp
public enum SkillId
{
    None = 0,
}

[StaticDataRecord("GameItems", "Skills")]
public sealed partial record SkillRecord(
    [Key] SkillId Id,
    string Name);

public partial class SkillTable : StaticDataTable<SkillRecord>;
```

|       | **A** | **B**    |
|-------|-------|----------|
| **1** | Id    | Name     |
| **2** | 1001  | Fireball |
| **3** | 1002  | Heal     |

데이터 작업자는 `Id` 컬럼에 숫자를 자유롭게 적습니다. 멤버로 선언하지 않은 숫자도 읽으므로 행을 추가할 때 enum 을 고치지 않아도 됩니다.

코드에서는 그 숫자가 `SkillId` 타입입니다. `int` 변수나 다른 enum 의 값은 `SkillId` 에 대입할 수 없어서 강타입 래퍼처럼 ID 를 바꿔 쓴 코드가 컴파일되지 않습니다.

```csharp
var heal = tables.SkillTable.Get((SkillId)1002);

int number = 1002;
SkillId id = number;              // 컴파일되지 않습니다.
tables.SkillTable.Get(number);    // 컴파일되지 않습니다.
```

- 멤버로 선언하지 않은 숫자는 그 숫자를 enum 타입으로 바꾼 값으로 읽습니다. `(SkillId)1002` 는 `ToString()` 이 `1002` 이고 `Enum.IsDefined` 가 `false` 입니다.
- 숫자는 enum 의 기반 타입으로 읽습니다. `enum SkillId : byte` 로 선언했다면 `byte` 의 범위를 벗어난 숫자는 오류입니다.
- 멤버를 하나도 선언하지 않은 enum 도 키로 쓸 수 있습니다. `enum SkillId : long { }` 로 선언하면 셀에는 `long` 범위의 숫자만 적습니다.

### 멤버를 선언한 enum

멤버를 선언하면 셀에 멤버 이름도 적을 수 있고 코드에서 이름으로 찾을 수 있습니다.

```csharp
public enum SkillId
{
    None = 0,
    Fireball = 1001,
    Heal = 1002,
}
```

```csharp
var heal = tables.SkillTable.Get(SkillId.Heal);
```

키로 쓰는 enum 은 `Fireball = 1001` 처럼 멤버마다 값을 적어야 합니다. 값을 적지 않으면 멤버를 추가하거나 순서를 바꿀 때 숫자가 바뀌어 시트에 적은 숫자가 다른 멤버를 가리키게 됩니다. 값이 없는 멤버가 있으면 프로젝트 빌드가 `SDP0037` 오류로 멈춥니다.

키로 쓰는 enum 은 레코드와 같은 어셈블리에 선언합니다. 다른 어셈블리에 선언한 enum 은 멤버에 값을 적었는지 확인할 수 없어 `SDP0037` 이 나지 않습니다.

|셀에 적은 값|읽은 결과|
|-|-|
|`Heal`|`SkillId.Heal`|
|`1002`|`SkillId.Heal`. 멤버 이름과 그 멤버의 숫자는 같은 키입니다. 한 행에 `Heal` 을 적고 다른 행에 `1002` 를 적으면 키 중복으로 추출과 로드가 실패합니다|
|`1003`|`(SkillId)1003`. 멤버로 선언하지 않은 숫자는 그 숫자를 enum 타입으로 바꾼 값이 됩니다|
|`heal`|오류. 멤버 이름은 대소문자까지 같아야 합니다|
|앞뒤에 공백이 있는 `Heal`, `1002`|오류. 멤버 이름이든 숫자든 같습니다|

### 컬럼마다 적을 수 있는 값

숫자를 받는 것은 키 컬럼과 enum 키를 가리키는 외래 키 컬럼입니다. 그 밖의 enum 컬럼에는 멤버 이름만 적습니다.

![enum 타입의 셀에 숫자를 적을 수 있는지 정하는 순서. 컬럼이 키이면 멤버 이름과 숫자를 모두 적을 수 있고 멤버로 선언하지 않은 숫자도 적을 수 있습니다. enum 을 감싼 강타입 래퍼 키도 같습니다. 키가 아니어도 enum 키를 가리키는 외래 키 컬럼이면 멤버 이름과 숫자를 모두 적을 수 있고 그 값이 가리키는 컬럼에 있는지는 로드할 때 검사합니다. 둘 다 아니면 멤버 이름만 적을 수 있습니다.](./images/enum-cell-number-flow.svg)

- 한 enum 을 어떤 레코드는 키로 쓰고 다른 레코드는 키가 아닌 컬럼으로 써도 됩니다. 키가 아닌 쪽에는 멤버 이름만 적습니다.
- enum 을 감싼 강타입 래퍼는 감싼 enum 과 같은 규칙으로 읽습니다. 래퍼 타입의 컬럼이 키이면 숫자를 받고 키가 아니면 멤버 이름만 받습니다. 키로 쓰면 감싼 enum 의 멤버마다 값을 적어야 하는 것도 같습니다.
- `SkillId?` 로 선언한 컬럼과 컬렉션의 원소도 같은 규칙입니다.
- 집합의 원소나 딕셔너리의 키에 `Heal` 과 `1002` 를 함께 적으면 같은 값이므로 중복 오류입니다.
- `[Key] Slot Id` 의 `Slot(int Index, SkillId Skill)` 처럼 `[Key]` 를 붙인 중첩 레코드 안의 enum 컬럼은 키가 아닌 컬럼과 같아 멤버 이름만 적습니다.

### enum 키를 가리키는 외래 키

키가 `SkillId` 인 테이블은 `SkillId` 컬럼으로 가리킵니다. `[ForeignKey("SkillTable", "Id")] int SkillNumber` 처럼 enum 의 기반 타입과 같은 숫자 컬럼이나 `string` 컬럼으로도 가리킬 수 있습니다. 컬럼의 타입마다 셀에 적는 값은 [키가 enum 인 테이블을 가리킬 때](../../guide-code/02-foreign-keys.md#키가-enum-인-테이블을-가리킬-때) 에 있습니다.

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

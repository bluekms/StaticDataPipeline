# 테이블 사이의 참조 검증

한 시트의 컬럼이 다른 시트의 값을 가리킬 때 그 값이 실제로 있는지 검사하도록 선언하는 방법을 설명합니다. 퀘스트의 보상 아이템 ID 가 아이템 시트에 있는지 보는 검사가 그런 예입니다.

## 왜 선언해야 하는가

추출기는 시트를 하나씩 읽기 때문에 다른 시트의 값을 알지 못합니다. 그래서 없는 아이템 ID 를 적은 퀘스트 시트도 추출은 성공합니다. 아무 선언도 하지 않으면 이 실수는 프로그램이 그 ID 로 아이템을 찾다가 실패할 때에야 드러납니다.

참조하는 컬럼에 `[ForeignKey]` 나 `[SwitchForeignKey]` 를 붙이면 Sdp 가 데이터를 로드할 때 모든 행의 참조를 검사합니다. 하나라도 어긋나면 로드가 실패하고 어느 시트의 어느 값이 어긋났는지 알려 줍니다.

|Attribute|쓰는 때|
|-|-|
|`[ForeignKey]`|컬럼이 늘 같은 테이블을 가리킬 때|
|`[SwitchForeignKey]`|같은 레코드의 다른 컬럼 값에 따라 가리키는 테이블이 달라질 때|

## `[ForeignKey]` 선언

[시작하기](../01-getting-started.md) 의 `QuestRecord.RewardItemId` 가 아이템의 `Id` 를 가리키도록 선언합니다.

```csharp
[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    string Title,
    [ForeignKey("ItemTable", "Id")] int RewardItemId);
```

|인자|뜻|
|-|-|
|첫째 `"ItemTable"`|가리키는 테이블. **TableSet 의 파라미터 이름** 을 적습니다. 테이블의 타입 이름이 아닙니다|
|둘째 `"Id"`|그 테이블의 레코드에서 가리키는 파라미터의 이름|

```csharp
public sealed partial record TableSet(
    ItemTable ItemTable,
    HeroTable HeroTable,
    QuestTable QuestTable);
```

TableSet 의 파라미터를 `ItemTable Items` 로 선언했다면 `[ForeignKey("Items", "Id")]` 로 적습니다.

가리킬 수 있는 대상에는 조건이 있습니다.

- 가리키는 테이블이 같은 TableSet 에 있어야 합니다.
- 가리키는 컬럼은 단일 값이어야 합니다. 컬렉션 컬럼은 가리킬 수 없습니다.
- 두 컬럼의 타입이 같아야 합니다. `int` 컬럼은 `int` 컬럼을 가리킵니다. 키가 `ItemId(int Value)` 같은 [강타입 래퍼](../reference/types/strongly-typed-wrappers.md) 인 테이블은 래퍼가 감싼 타입의 컬럼으로도 가리킬 수 있습니다. 이때는 `int` 컬럼으로 가리킵니다. 키가 enum 인 테이블도 다른 타입의 컬럼으로 가리킬 수 있습니다. 이 경우는 [키가 enum 인 테이블을 가리킬 때](#키가-enum-인-테이블을-가리킬-때) 에서 설명합니다.
- `[ForeignKey]` 를 붙인 `int` 컬럼은 값이 없을 수 있는 컬럼(`int?`)을 가리킬 수 없습니다. 반대로 `int?` 컬럼은 `int` 컬럼과 `int?` 컬럼을 모두 가리킬 수 있습니다.
- 가리키는 컬럼에 `[Key]` 가 없어도 됩니다. 이름 컬럼처럼 키가 아닌 컬럼도 가리킬 수 있습니다. 외래 키 검사에는 인덱스가 필요 없습니다. 프로그램에서 그 컬럼으로 레코드를 빠르게 찾으려면 해당 테이블에 [인덱스](./01-record-and-table.md#키가-아닌-컬럼으로-찾기) 를 둡니다.
- 같은 테이블의 컬럼도 가리킬 수 있습니다. 선행 퀘스트가 그런 예입니다.
- `[ForeignKey]` 는 한 파라미터에 하나만 붙입니다.
- 검사는 TableSet 에 넣은 테이블의 레코드에만 합니다. TableSet 에 넣지 않은 테이블의 레코드는 선언이 틀려도 오류가 나지 않습니다.

## 검사하는 때와 실패했을 때

검사는 두 번에 나누어 합니다.

|때|검사하는 것|실패 결과|
|-|-|-|
|프로젝트를 빌드할 때|선언이 맞는지. 테이블과 컬럼의 이름, 타입|`SDP` 로 시작하는 오류로 빌드가 멈춥니다|
|`LoadAsync` 로 로드할 때|시트에 적은 값이 가리키는 테이블에 있는지|`AggregateException` 을 던지고 `Current` 는 바뀌지 않습니다|

`Quests` 시트의 한 행에 아이템 시트에 없는 `9` 를 적었다면 `LoadAsync` 가 `AggregateException` 을 던집니다. 예외의 문구는 `외래 키 검증에 실패했습니다.` 로 시작하고 어긋난 값은 `InnerExceptions` 에 하나씩 들어 있습니다.

```
'GameItems' Excel 파일의 'Quests' 시트: 'QuestRecord.RewardItemId'의 '9' 값이 'ItemTable.Id'에 없습니다.
```

- 문구는 고쳐야 할 Excel 파일과 시트의 이름으로 시작합니다.
- 레코드에 `[Key]` 를 붙인 파라미터가 있으면 `'QuestRecord[Id=2].RewardItemId'` 처럼 그 행의 키 값도 함께 나옵니다.
- 어긋난 값이 여럿이면 `InnerExceptions` 에 값마다 하나씩 들어갑니다.
- 오류 문구는 실행 환경의 표시 언어를 따릅니다. 이 문서의 예는 한글입니다.

```csharp
try
{
    await staticData.LoadAsync("./csv");
}
catch (AggregateException exception)
{
    var messages = exception.InnerExceptions
        .Select(inner => inner.Message)
        .ToList();
}
```

`messages` 는 화면이나 에디터 창에 보여 줄 문구입니다. 오류의 내용은 Sdp 가 이미 로그에 남기므로 `catch` 에서 다시 로그에 남기지 않습니다. 로그의 모양은 [로그](./03-load.md#로그) 에서 설명합니다.

추출기는 이 검사를 하지 않습니다. 데이터를 올리기 전에 어긋난 값을 잡으려면 추출한 CSV 를 한 번 로드해 보아야 합니다. 이 일을 자동으로 하는 방법은 [빌드 파이프라인 구성 방법](./05-build-pipeline.md) 에서 설명합니다.

## 값이 없을 수 있는 컬럼

```csharp
[StaticDataRecord("GameItems", "Quests")]
public sealed partial record QuestRecord(
    int Id,
    string Title,
    [ForeignKey("ItemTable", "Id")] int RewardItemId,
    [NullString("-")][ForeignKey("QuestTable", "Id")] int? PrevQuestId);
```

값이 없는 행은 검사하지 않고 값이 있는 행만 검사합니다. `PrevQuestId` 는 `int?` 이지만 가리키는 `Id` 컬럼은 `int` 여도 됩니다.

## 컬렉션 컬럼

```csharp
[StaticDataRecord("GameItems", "Heroes")]
public sealed partial record HeroRecord(
    int Id,
    string Name,
    [SingleColumnCollection(",")][ForeignKey("ItemTable", "Id")] ImmutableArray<int> StartItemIds);
```

원소마다 검사합니다. 한 셀에 이어 적는 컬렉션과 여러 셀에 나누어 적는 컬렉션 모두 같습니다.

어긋난 원소는 문구에 번호와 함께 나옵니다. `StartItemIds` 셀에 `2,7` 을 적었고 아이템 시트에 `7` 이 없다면 다음처럼 나옵니다. 번호는 0 부터 셉니다.

```
'GameItems' Excel 파일의 'Heroes' 시트: 'HeroRecord.StartItemIds[1]'의 '7' 값이 'ItemTable.Id'에 없습니다.
```

원소에 값이 없을 수 있는 컬렉션(`ImmutableArray<int?>`)에도 붙일 수 있습니다. 값이 없는 원소는 건너뛰고 값이 있는 원소만 검사합니다.

## 중첩 레코드의 파라미터

중첩 레코드의 파라미터에도 `[ForeignKey]` 를 붙일 수 있습니다. 몬스터가 떨어뜨리는 아이템을 중첩 레코드의 컬렉션으로 선언한 예입니다.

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

`Monsters` 시트의 헤더는 `Drops[0].ItemId`, `Drops[0].Rate`, `Drops[1].ItemId` 처럼 이어지고 검사는 `ItemId` 셀마다 합니다. 어긋난 값을 알리는 문구에는 헤더와 같은 경로가 나옵니다. `Drops[2].ItemId` 셀에 아이템 시트에 없는 `9` 를 적었다면 다음처럼 나옵니다.

```
'GameItems' Excel 파일의 'Monsters' 시트: 'MonsterRecord[Id=1].Drops[2].ItemId'의 '9' 값이 'ItemTable.Id'에 없습니다.
```

중첩 레코드의 파라미터에 붙인 `[SwitchForeignKey]` 도 같은 방식으로 검사합니다.

## 값에 따라 가리키는 테이블이 다를 때

보상의 종류가 아이템이면 아이템 시트를, 재화이면 재화 시트를 가리키는 컬럼은 `[SwitchForeignKey]` 로 선언합니다. 종류마다 한 줄씩 붙입니다.

```csharp
public enum RewardKind
{
    Item,
    Currency,
}

[StaticDataRecord("GameItems", "Rewards")]
public sealed partial record RewardRecord(
    [Key] int Id,
    RewardKind Kind,
    [SwitchForeignKey(nameof(Kind), "Item", "ItemTable", "Id")]
    [SwitchForeignKey(nameof(Kind), "Currency", "CurrencyTable", "Id")]
    int TargetId,
    int Amount);
```

|인자|뜻|
|-|-|
|첫째 `nameof(Kind)`|조건 컬럼. 같은 레코드에 있는 파라미터의 이름|
|둘째 `"Item"`|조건 컬럼이 이 값일 때 이 줄을 적용합니다. 문자열로 적고 조건 컬럼의 타입에 맞춰 읽습니다. enum 이면 멤버 이름, 숫자이면 숫자, `bool` 이면 `"true"` 나 `"false"` 입니다|
|셋째 `"ItemTable"`|그때 가리키는 테이블. TableSet 의 파라미터 이름|
|넷째 `"Id"`|그 테이블의 레코드에서 가리키는 파라미터의 이름|

`Rewards` 시트가 다음과 같다면 4행까지는 통과하고 5행에서 실패합니다. 재화 시트에 `9` 가 없기 때문입니다.

|       | **A** | **B**    | **C**    | **D**  |
|-------|-------|----------|----------|--------|
| **1** | Id    | Kind     | TargetId | Amount |
| **2** | 1     | Item     | 1        | 10     |
| **3** | 2     | Currency | 1        | 500    |
| **4** | 3     | Item     | 2        | 1      |
| **5** | 4     | Currency | 9        | 100    |

```
'GameItems' Excel 파일의 'Rewards' 시트: 'RewardRecord[Id=4].TargetId'의 '9' 값이 'CurrencyTable.Id'에 없습니다('Kind' 컬럼의 값이 'Currency'일 때).
```

조건 컬럼의 값이 어느 줄과도 맞지 않는 행도 실패합니다. `RewardKind` 에 `Exp` 를 추가하고 `[SwitchForeignKey]` 는 그대로 두었다면 `Kind` 가 `Exp` 인 행에서 다음처럼 나옵니다.

```
'GameItems' Excel 파일의 'Rewards' 시트: 'RewardRecord[Id=5].TargetId': 'Kind' 컬럼의 'Exp' 값과 맞는 [SwitchForeignKey] 조건이 없습니다.
```

- 한 파라미터에 붙인 `[SwitchForeignKey]` 는 모두 같은 조건 컬럼을 써야 합니다.
- 같은 조건 값을 두 번 적을 수 없습니다.
- 한 파라미터에 `[ForeignKey]` 와 `[SwitchForeignKey]` 를 함께 붙일 수 없습니다.
- `[SwitchForeignKey]` 를 붙인 `int` 컬럼은 값이 없을 수 있는 컬럼(`int?`)도 가리킬 수 있습니다. 가리키는 컬럼의 값이 비어 있는 행은 찾는 대상에서 빠집니다.

## 키가 enum 인 테이블을 가리킬 때

키를 enum 으로 선언한 테이블은 같은 enum 타입의 컬럼뿐 아니라 숫자 컬럼과 `string` 컬럼으로도 가리킬 수 있습니다. 외래 키 컬럼의 셀에 적을 수 있는 값은 가리키는 컬럼의 셀과 같습니다. 키 컬럼은 멤버 이름과 숫자를 받으므로 키를 가리키는 컬럼도 둘 다 받습니다.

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

[StaticDataRecord("GameItems", "SkillBooks")]
public sealed partial record SkillBookRecord(
    int Id,
    [ForeignKey("SkillTable", "Id")] SkillId Skill,
    [ForeignKey("SkillTable", "Id")] int SkillNumber,
    [ForeignKey("SkillTable", "Id")] string SkillName);
```

|컬럼의 타입|셀에 적는 값|찾는 방법|
|-|-|-|
|`SkillId`|`Heal` 이나 `1002`|enum 키 셀처럼 멤버 이름이나 숫자를 enum 값으로 바꾼 뒤 같은 enum 값을 찾습니다. `1003` 처럼 멤버로 선언하지 않은 숫자도 적을 수 있습니다|
|`int`|`1002`|숫자가 같은 enum 값을 찾습니다. 컬럼의 타입은 enum 의 기반 타입과 같아야 합니다. `enum SkillId : byte` 로 선언했다면 `byte` 컬럼으로 가리킵니다|
|`string`|`Heal` 이나 `1002`|enum 키 셀처럼 멤버 이름이나 숫자를 enum 값으로 바꾼 뒤 그 enum 값을 찾습니다. 멤버 이름은 대소문자까지 같아야 합니다. `string` 컬럼은 추출할 때 어떤 글자든 받고 값이 맞는지는 로드할 때 검사합니다|

`SkillBooks` 시트의 `SkillName` 셀에 스킬 시트에 없는 `Meteor` 를 적었다면 다음처럼 나옵니다.

```
'GameItems' Excel 파일의 'SkillBooks' 시트: 'SkillBookRecord.SkillName'의 'Meteor' 값이 'SkillTable.Id'에 없습니다.
```

- 키로 쓰는 enum 은 `Fireball = 1001` 처럼 멤버마다 값을 적어야 합니다. 값을 적지 않으면 멤버를 추가하거나 순서를 바꿀 때 숫자가 바뀌어 시트에 적은 숫자가 다른 멤버를 가리키게 됩니다. 값이 없는 멤버가 있으면 프로젝트 빌드가 `SDP0037` 오류로 멈춥니다.
- `[SwitchForeignKey]` 에서는 줄마다 가리키는 키의 타입이 달라도 됩니다. `int TargetId` 한 컬럼이 키가 `int` 인 아이템 테이블과 키가 enum 인 스킬 테이블을 함께 가리킬 수 있습니다.
- 키가 `SkillKey(SkillId Value)` 처럼 enum 을 감싼 강타입 래퍼인 테이블도 같습니다. `SkillKey` 컬럼, `SkillId` 컬럼, 숫자 컬럼, `string` 컬럼으로 가리킬 수 있고 셀에 적는 값도 위 표와 같습니다.

### 키가 아닌 enum 컬럼을 가리킬 때

`[Key] int Id, SkillId Skill` 로 선언한 레코드의 `Skill` 처럼 키가 아닌 enum 컬럼도 가리킬 수 있습니다. 이 컬럼의 셀에는 멤버 이름만 적으므로 가리키는 컬럼에도 멤버 이름을 적습니다. 숫자 컬럼에만 멤버의 숫자를 적습니다.

|컬럼의 타입|셀에 적는 값|이유|
|-|-|-|
|`SkillId`|`Heal`|가리키는 컬럼의 셀과 같은 규칙이라 멤버 이름만 가능|
|`int`|`1002`|숫자 컬럼에는 이름을 적을 수 없어 멤버의 숫자를 적습니다. 그 숫자의 멤버가 가리키는 컬럼에 있어야 합니다|
|`string`|`Heal`|가리키는 컬럼의 셀과 같은 규칙이라 멤버 이름만 가능. `1002` 는 불가능|

- 숫자 컬럼으로 가리킬 enum 은 `Fireball = 1001` 처럼 멤버마다 값을 적어야 합니다. 값이 없는 멤버가 있으면 프로젝트 빌드가 `SDP0233` 오류로 멈춥니다. `SkillId` 컬럼과 `string` 컬럼은 이름으로 가리키므로 값을 적지 않은 enum 도 가리킬 수 있습니다.
- `string` 컬럼은 가리키는 컬럼에 `[Key]` 가 있을 때만 숫자를 받습니다. 가리키는 컬럼이 키를 가리키는 외래 키 컬럼이어서 `1003` 같은 숫자를 담고 있어도 멤버 이름만 받습니다. 숫자로 가리키려면 키가 있는 테이블을 바로 가리킵니다.
- `SkillId` 를 `[Key]` 로 쓰는 레코드가 따로 있으면 `SkillId` 타입의 외래 키 컬럼은 추출할 때 숫자도 받습니다. 추출기는 외래 키가 어느 컬럼을 가리키는지 모르기 때문입니다. 그 숫자의 멤버가 가리키는 컬럼에 있는지는 로드할 때 검사합니다.

## 다음에 읽을 것

- 두 Attribute 의 모든 인자와 조건 값을 적는 형식은 [`[ForeignKey]`](../reference/attributes/ForeignKey.md) 와 [`[SwitchForeignKey]`](../reference/attributes/SwitchForeignKey.md) 에서 설명합니다.
- 프로젝트를 빌드할 때 나는 `SDP` 오류의 뜻과 고치는 방법은 [진단 코드](../reference/diagnostics.md) 에서 설명합니다.
- `LoadAsync` 와 `Current` 는 [로드 및 조회](./03-load.md) 에서 설명합니다.
- 데이터 작업자가 이 오류를 만났을 때 읽는 문서는 [추출해서 데이터 확인](../guide-data/02-extract.md) 입니다.

---

[목차](../README.md)

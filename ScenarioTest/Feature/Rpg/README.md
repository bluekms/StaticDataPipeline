# Rpg 주제

시나리오 테스트가 쓰는 RPG 게임 예제다. Excel 파일 하나(`Excel/Rpg.xlsx`)의 시트 17개를 레코드 19개가 읽어 테이블 20개를 만든다.

| 폴더 | 내용 |
|---|---|
| `Excel` | 정상 Excel 파일 |
| `Records` | 시트의 컬럼을 선언한 레코드 |
| `Tables` | 레코드를 담는 테이블 |
| `RpgStaticData.cs` | 테이블 묶음(`RpgStaticData.TableSet`) |
| `Golden` | 정상 Excel 파일을 추출한 CSV 와 헤더 목록 |
| `Broken` | 한 군데씩 망가뜨린 Excel 파일. 설명은 `Broken/README.md` |

## 테이블 관계

관계가 있는 테이블끼리 다섯 묶음으로 나눠 그렸다. `ItemTable` 과 `CurrencyTable` 은 여러 묶음에 나온다.

| 그림에서 | 뜻 |
|---|---|
| 선 | 외래 키. 선의 글자는 외래 키가 걸린 컬럼이고, 선이 닿는 쪽 테이블의 `Id` 를 가리킨다 |
| 실선 | 항상 그 테이블을 가리킨다 |
| 점선 | 행마다 가리키는 테이블이 다르다 |
| 상자 안 | 키와 외래 키 컬럼만 적었다. 나머지 컬럼은 `Records` 의 선언에 있다 |

### 상점과 뽑기

아이템을 내주는 두 테이블이다. 상점은 재화를 받고 아이템을 주고, 뽑기는 등급마다 뽑히는 아이템을 정한다.

```mermaid
erDiagram
    ItemTable ||--o{ ShopTable : "ItemIds[]"
    CurrencyTable ||--o{ ShopTable : "Prices[].Key.Currency"
    ItemTable ||--o{ GachaTable : "PickupItemIds[]"

    ItemTable {
        ItemId Id PK
    }
    CurrencyTable {
        CurrencyId Id PK
    }
    ShopTable {
        ShopItemId Id PK
        ItemId[] ItemIds FK
        Price[] Prices FK
    }
    GachaTable {
        GachaGrade Grade PK
        ItemId[] PickupItemIds FK
    }
```

### 몬스터, 퀘스트, 스테이지

몬스터를 중심으로 묶인다. 퀘스트는 잡을 몬스터와 모을 아이템을, 스테이지는 보스를 가리킨다.

`QuestTable.PrevQuestId` 는 자기 테이블을 가리키고, 첫 퀘스트는 이 셀을 비워 둔다.

`StageServerTable` 과 `StageClientTable` 은 서로 가리키지 않는다. Stages 시트 하나를 서버와 클라이언트가 각자 필요한 컬럼만 읽는다.

Boss 컬럼은 서버가 `MonsterId` 로, 클라이언트가 `string` 으로 읽는다. `MonsterTable` 의 키는 enum 이고 클라이언트의 Boss 는 enum 셀처럼 멤버 이름이나 숫자로 가리킨다.

```mermaid
erDiagram
    ItemTable ||--o{ MonsterTable : "Drops[].ItemId"
    SkillTable ||--o{ MonsterTable : "Skills[]"
    MonsterTable ||--o{ QuestTable : "Kill.Monster"
    ItemTable ||--o{ QuestTable : "Collect.Item, Rewards[].Item"
    QuestTable |o--o{ QuestTable : "PrevQuestId"
    MonsterTable ||--o{ StageServerTable : "Boss"
    MonsterTable ||--o{ StageClientTable : "Boss"

    ItemTable {
        ItemId Id PK
    }
    SkillTable {
        SkillId Id PK
    }
    MonsterTable {
        MonsterId Id PK
        Drop[] Drops FK
        SkillId[] Skills FK
    }
    QuestTable {
        QuestId Id PK
        QuestId PrevQuestId FK
        KillGoal Kill FK
        CollectGoal Collect FK
        QuestReward[] Rewards FK
    }
    StageServerTable {
        StageId Id PK
        MonsterId Boss FK
    }
    StageClientTable {
        StageId Id PK
        string Boss FK
    }
```

### 보상

한 컬럼이 아이템, 재화, 스킬 가운데 하나를 가리키는 테이블이다.

`RewardTable.TargetId` 는 `Kind` 가 Item 이면 `ItemTable`, Currency 면 `CurrencyTable`, Skill 이면 `SkillTable` 을 가리킨다(`[SwitchForeignKey]`).

`SkillTable` 의 키는 enum 인 `SkillId` 다. `TargetId` 는 int 이므로 스킬 보상의 셀에는 스킬 이름이 아니라 숫자(Fireball 이면 1001)를 적는다.

```mermaid
erDiagram
    ItemTable |o..o{ RewardTable : "TargetId (Kind=Item)"
    CurrencyTable |o..o{ RewardTable : "TargetId (Kind=Currency)"
    SkillTable |o..o{ RewardTable : "TargetId (Kind=Skill)"

    ItemTable {
        ItemId Id PK
    }
    CurrencyTable {
        CurrencyId Id PK
    }
    SkillTable {
        SkillId Id PK
    }
    RewardTable {
        int Id PK
        RewardKind Kind
        int TargetId FK
    }
```

### 시즌 패스

`SeasonPassTable.RewardId` 는 `IsPremium` 이 false 면 무료 보상을, true 면 유료 보상을 가리킨다. 무료 보상은 재화를, 유료 보상은 아이템을 준다.

```mermaid
erDiagram
    FreeRewardTable |o..o{ SeasonPassTable : "RewardId (IsPremium=false)"
    PremiumRewardTable |o..o{ SeasonPassTable : "RewardId (IsPremium=true)"
    CurrencyTable ||--o{ FreeRewardTable : "CurrencyId"
    ItemTable ||--o{ PremiumRewardTable : "ItemId"

    ItemTable {
        ItemId Id PK
    }
    CurrencyTable {
        CurrencyId Id PK
    }
    FreeRewardTable {
        FreeRewardId Id PK
        CurrencyId CurrencyId FK
    }
    PremiumRewardTable {
        PremiumRewardId Id PK
        ItemId ItemId FK
    }
    SeasonPassTable {
        int Id PK
        bool IsPremium
        int RewardId FK
    }
```

### 시즌 보상

`SeasonRewardTable.ItemId` 는 시즌 시작일에 따라 옛 시즌 아이템이나 새 시즌 아이템을 가리킨다.

`SeasonItemTable` 은 OldSeasonItems 시트를, `SeasonItemTableV2` 는 SeasonItems 시트를 읽는다.

```mermaid
erDiagram
    SeasonItemTable |o..o{ SeasonRewardTable : "ItemId (SeasonStartDay=2026-06-01)"
    SeasonItemTableV2 |o..o{ SeasonRewardTable : "ItemId (SeasonStartDay=2026-11-01)"

    SeasonItemTable {
        SeasonItemId Id PK
    }
    SeasonItemTableV2 {
        SeasonItemId Id PK
    }
    SeasonRewardTable {
        int Id PK
        DateOnly SeasonStartDay
        int ItemId FK
    }
```

### 관계가 없는 테이블

`BuffTable` 과 `DebuffTable` 은 외래 키가 없고 다른 테이블도 이 둘을 가리키지 않는다. Buffs 시트 하나를 `IsDebuff` 값으로 나눠 만든 두 테이블이다.

`EventPeriodServerTable` 과 `EventPeriodClientTable` 도 외래 키가 없다. EventPeriods 시트의 같은 컬럼을 서버는 `DateOnly`, 클라이언트는 `DateTime` 으로 읽는다. 두 레코드에 붙은 `[Interval]` 이 같은 이벤트의 기간끼리 겹치는 것을 추출과 로드에서 잡는다.

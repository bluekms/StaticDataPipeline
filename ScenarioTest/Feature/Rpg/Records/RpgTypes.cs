namespace ScenarioTest.Records.Rpg;

// 여러 Record 가 함께 쓰는 enum 만 둔다. 한 Record 에서만 쓰는 타입은 그 Record 의 파일에 있다.
public enum Rarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary,
}

public enum SkillId
{
    Fireball = 1001,
    Heal = 1002,
}

public enum MonsterId
{
    Slime = 1001,
    Goblin = 1002,
    BossDragon = 9001,
}

using Sdp.Attributes;

namespace ScenarioTest.Records.Rpg;

public enum RewardKind
{
    Item,
    Currency,
    Skill,
}

// enum 조건 [SwitchForeignKey]. 세 타겟의 키 타입이 서로 달라(강타입 ItemId, CurrencyId 와 enum SkillId) 컬럼은 int 로 둔다.
// SkillId 는 enum 이라 TargetId 의 숫자를 enum 값의 숫자와 비교한다.
[StaticDataRecord("Rpg", "Rewards")]
public sealed partial record RewardRecord(
    [Key] int Id,

    RewardKind Kind,

    [SwitchForeignKey(nameof(Kind), "Item", "ItemTable", "Id")]
    [SwitchForeignKey(nameof(Kind), "Currency", "CurrencyTable", "Id")]
    [SwitchForeignKey(nameof(Kind), "Skill", "SkillTable", "Id")]
    int TargetId,

    [Range(typeof(long), "1", "9223372036854775807")] long Amount);

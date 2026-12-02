using Sdp.Attributes;

namespace ScenarioTest.Records.Rpg;

public enum RewardKind
{
    Item,
    Currency,
}

// enum 조건 [SwitchForeignKey]. 두 타겟의 키가 서로 다른 강타입 래퍼(ItemId, CurrencyId)라 컬럼은 int 로 둔다.
[StaticDataRecord("Rpg", "Rewards")]
public sealed partial record RewardRecord(
    [Key] int Id,

    RewardKind Kind,

    [SwitchForeignKey(nameof(Kind), "Item", "ItemTable", "Id")]
    [SwitchForeignKey(nameof(Kind), "Currency", "CurrencyTable", "Id")]
    int TargetId,

    [Range(typeof(long), "1", "9223372036854775807")] long Amount);

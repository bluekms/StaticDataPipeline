using Sdp.Attributes;

namespace ScenarioTest.Records.Rpg;

// bool 조건 [SwitchForeignKey]. 두 타겟의 키가 서로 다른 강타입 래퍼라 컬럼은 int 로 둔다.
[StaticDataRecord("Rpg", "SeasonPass")]
public sealed partial record SeasonPassRecord(
    [Key] int Id,

    [Range(1, 100)] byte Level,

    bool IsPremium,

    [SwitchForeignKey(nameof(IsPremium), "false", "FreeRewardTable", "Id")]
    [SwitchForeignKey(nameof(IsPremium), "true", "PremiumRewardTable", "Id")]
    int RewardId);

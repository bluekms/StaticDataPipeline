using Sdp.Attributes;

namespace ScenarioTest.Records.Rpg;

// StaticDataRecord 인 SeasonPassRecord 의 [SwitchForeignKey] IsPremium=false 쪽 타겟.
[StaticDataRecord("Rpg", "FreeRewards")]
public sealed partial record FreeRewardRecord(
    [Key] FreeRewardRecord.FreeRewardId Id,
    [ForeignKey("CurrencyTable", "Id")] CurrencyRecord.CurrencyId CurrencyId,
    [Range(1, 999_999)] uint Amount)
{
    public record struct FreeRewardId(int Value);
}

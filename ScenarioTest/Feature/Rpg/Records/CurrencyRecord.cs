using Sdp.Attributes;

namespace ScenarioTest.Records.Rpg;

// 재화. [SwitchForeignKey] 의 두 번째 타겟이다.
[StaticDataRecord("Rpg", "Currencies")]
public sealed partial record CurrencyRecord(
    [Key] CurrencyRecord.CurrencyId Id,
    string Name,
    long Cap)
{
    public record struct CurrencyId([Range(900, 999)] int Value);
}

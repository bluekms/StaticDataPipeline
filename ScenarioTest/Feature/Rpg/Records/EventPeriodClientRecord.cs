using Sdp.Attributes;

namespace ScenarioTest.Records.Rpg;

// EventPeriods 시트의 클라이언트 쪽 Record. 유니티에는 DateOnly 가 없어 같은 열을 DateTime 으로 읽는다.
// 형식과 [Interval] 은 EventPeriodServerRecord 와 같아야 한다. 두 Record 가 CSV 한 칸의 같은 글자를 읽는다.
[StaticDataRecord("Rpg", "EventPeriods")]
[Interval(nameof(StartDay), nameof(EndDay), GroupBy = nameof(EventId), EndInclusive = true)]
public sealed partial record EventPeriodClientRecord(
    [Key] int Id,
    EventPeriodClientRecord.EventKey EventId,
    [DateTimeFormat("yyyy-MM-dd")] DateTime StartDay,
    [DateTimeFormat("yyyy-MM-dd")] DateTime EndDay)
{
    public record struct EventKey(int Value);
}

using Sdp.Attributes;

namespace ScenarioTest.Records.Rpg;

// EventPeriods 시트의 서버 쪽 Record. 같은 이벤트의 기간끼리 겹치면 안 되고, 종료일은 기간에 들어간다.
// 클라이언트는 같은 열을 EventPeriodClientRecord 로 읽는다.
[StaticDataRecord("Rpg", "EventPeriods")]
[Interval(nameof(StartDay), nameof(EndDay), GroupBy = nameof(EventId), EndInclusive = true)]
public sealed partial record EventPeriodServerRecord(
    [Key] int Id,
    EventPeriodServerRecord.EventKey EventId,
    [DateTimeFormat("yyyy-MM-dd")] DateOnly StartDay,
    [DateTimeFormat("yyyy-MM-dd")] DateOnly EndDay)
{
    public record struct EventKey(int Value);
}

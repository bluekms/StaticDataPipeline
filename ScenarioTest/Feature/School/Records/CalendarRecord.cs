using Sdp.Attributes;

namespace ScenarioTest.Records.School;

[StaticDataRecord("School", "Calendar")]
public sealed partial record CalendarRecord(
    [Key] int Id,

    string Title,

    [DateTimeFormat("yyyy-MM-dd")]
    [Range(typeof(DateOnly), "2026-03-01", "2027-02-28")]
    DateOnly Start,

    [DateTimeFormat("yyyy-MM-dd")]
    [NullString("")]
    [GreaterThanOrEqual(nameof(Start))]
    DateOnly? End, // 한쪽만 nullable 인 비교의 입력. 종료일이 빈 행은 검사하지 않는다

    bool IsHoliday);

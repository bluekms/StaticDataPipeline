using System.Collections.Immutable;
using Sdp.Attributes;

namespace ScenarioTest.Records.School;

// 동아리. StudentRecord.ClubId 의 외래 키 타겟. MeetingTime 은 샘플 Excel 파일에 Excel 시간 셀과 빈 셀이 섞여 있다.
[StaticDataRecord("School", "Clubs")]
public sealed partial record ClubRecord(
    [Key] int Id,

    string Name,

    [SingleColumnCollection(" / ")]
    [CountRange(1, 3)]
    ImmutableArray<System.DayOfWeek> MeetingDays,

    [NullString("미정")] bool? RequiresAudition,

    [NullString("")]
    [DateTimeFormat("HH:mm")]
    TimeOnly? MeetingTime);

using Sdp.Attributes;

namespace ScenarioTest.Records.School;

// School 의 enum 과 중첩 레코드를 레코드와 다른 파일에 두어 스캐너가 폴더 전체를 한 컴파일로 읽는 경로를 지나게 한다.
public enum Gender
{
    Male,
    Female,
}

public enum SubjectCode
{
    Korean = 0,
    Math = 1,
    English = 2,
    Science = 3,
    Social = 4,
    History = 5,
    PE = 6,
    Music = 7,
    Art = 8,
    Info = 9,
}

public enum Weekday
{
    Mon,
    Tue,
    Wed,
    Thu,
    Fri,
}

public enum MealType
{
    Lunch,
    Dinner,
}

public sealed record Seat([Range(1, 6)] byte Row, [Range(1, 6)] byte Col);

public sealed record Slot(ClassRoomRecord.ClassRoomId ClassRoomId, Weekday Day, [Range(1, 7)] byte Period);

public sealed record SubjectScore(
    [Key] SubjectCode Subject,
    [Range(0, 100)] int Score,
    [Range("A", "E")] char Rank);

public sealed record MealSlot([DateTimeFormat("yyyy-MM-dd")] DateTime Date, MealType Meal);

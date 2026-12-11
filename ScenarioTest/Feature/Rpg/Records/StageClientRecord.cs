using Sdp.Attributes;

namespace ScenarioTest.Records.Rpg;

// Stages 시트의 클라이언트 쪽 컬럼. 화면에 쓰는 값이다. 추출 CSV 는 두 레코드 컬럼의 합집합이고 각 로더는 자기 컬럼만 읽는다.
[StaticDataRecord("Rpg", "Stages")]
public sealed partial record StageClientRecord(
    [Key] StageClientRecord.StageId Id,
    string Name,
    [Range(1, 99)] byte RequiredLevel,
    [NullString("무제한")] uint? DailyLimit,
    [RegularExpression(@"^scenes/[a-z_]+\.unity$")] string ScenePath,
    [NullString("")] string? Bgm,
    [ForeignKey("MonsterTable", "Id")] string Boss) // 화면에 쓸 이름만 읽는다. enum 키인 MonsterTable.Id 를 가리키고, 셀은 enum 셀처럼 멤버 이름이나 숫자를 받는다.
{
    // 서버의 StageId 와 같은 컬럼을 읽지만, 실제 클라이언트는 서버 어셈블리의 타입을 참조할 수 없어 따로 둔다.
    public record struct StageId(int Value);
}

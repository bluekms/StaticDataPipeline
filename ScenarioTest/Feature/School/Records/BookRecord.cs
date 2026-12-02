using Sdp.Attributes;

namespace ScenarioTest.Records.School;

public record struct BookId(int Value);

// 도서. 다른 레코드와 달리 BookId 강타입 래퍼를 레코드 밖에 선언했다. Library Excel 파일의 독서 토론 모임과 추천 도서가 가리키는 타겟이다.
[StaticDataRecord("Library", "Books")]
public sealed partial record BookRecord(
    [Key] BookId Id,

    [NullString("")]
    [Range(typeof(ulong), "9780000000000", "9799999999999")]
    ulong? Isbn13,

    string Title,

    [Range(typeof(string), "000", "999.99")] string CallNumber,

    short PublishedYear,

    [NullString("-")] char? ShelfCode);

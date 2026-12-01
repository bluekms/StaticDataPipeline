namespace UnitTest.Utility;

// 외래 키 검증 문구는 한글과 영문에서 위치와 값의 순서가 다르다.
// 테스트를 돌리는 문화권에 따라 둘 중 하나가 나오므로 두 언어의 조각을 만들어 어느 하나와 맞는지 본다.
internal static class ForeignKeyMessageAssert
{
    public static void MissingValue(string message, string source, string value, string target)
    {
        var korean = "'" + source + "'의 '" + value + "' 값이 '" + target + "'에 없습니다.";
        var english = "Value '" + value + "' of '" + source + "' not found in '" + target + "'.";

        AssertContainsEither(message, korean, english);
    }

    public static void MissingValue(string message, string source, string value, string target, string condition)
    {
        var korean = "'" + source + "'의 '" + value + "' 값이 '" + target + "'에 없습니다('" + condition + "'일 때).";
        var english = "Value '" + value + "' of '" + source + "' not found in '" + target + "' (when '" + condition + "').";

        AssertContainsEither(message, korean, english);
    }

    public static void NoMatchingCondition(string message, string source, string condition)
    {
        var korean = "'" + source + "'의 [SwitchForeignKey] 조건 '" + condition + "'에 대응하는 분기가 없습니다.";
        var english = "[SwitchForeignKey] on '" + source + "' has no matching condition for '" + condition + "'.";

        AssertContainsEither(message, korean, english);
    }

    private static void AssertContainsEither(string message, string korean, string english)
    {
        var hasKorean = message.Contains(korean, StringComparison.Ordinal);
        var hasEnglish = message.Contains(english, StringComparison.Ordinal);

        Assert.True(
            hasKorean || hasEnglish,
            "문구에 \"" + korean + "\" 도 \"" + english + "\" 도 없다: " + message);
    }
}

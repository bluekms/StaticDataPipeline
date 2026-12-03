using Sdp.Manager;

namespace UnitTest.Utility;

internal static class ForeignKeyMessageAssert
{
    public static void MissingValue(string message, string source, string value, string target)
    {
        var record = Before(source, '.');
        var parameter = After(source, '.');
        var expected = TableSetLoaderHelper.FkValueNotFoundError(null, record, parameter, value, target);

        Assert.Contains(expected.Message, message, StringComparison.Ordinal);
    }

    public static void MissingValue(string message, string source, string value, string target, string condition)
    {
        var record = Before(source, '.');
        var parameter = After(source, '.');
        var conditionColumn = Before(condition, '=');
        var conditionValue = After(condition, '=');
        var expected = TableSetLoaderHelper.SwitchFkValueNotFoundError(
            null,
            record,
            parameter,
            value,
            target,
            conditionColumn,
            conditionValue);

        Assert.Contains(expected.Message, message, StringComparison.Ordinal);
    }

    public static void NoMatchingCondition(string message, string source, string condition)
    {
        var record = Before(source, '.');
        var parameter = After(source, '.');
        var conditionColumn = Before(condition, '=');
        var conditionValue = After(condition, '=');
        var expected = TableSetLoaderHelper.SwitchFkConditionNotMatchedError(
            null,
            record,
            parameter,
            conditionColumn,
            conditionValue);

        Assert.Contains(expected.Message, message, StringComparison.Ordinal);
    }

    private static string Before(string text, char separator)
    {
        return text[..text.IndexOf(separator, StringComparison.Ordinal)];
    }

    private static string After(string text, char separator)
    {
        return text[(text.IndexOf(separator, StringComparison.Ordinal) + 1)..];
    }
}

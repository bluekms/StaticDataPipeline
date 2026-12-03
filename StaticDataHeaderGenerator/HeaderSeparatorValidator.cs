using System.Globalization;
using CLICommonLibrary;
using StaticDataHeaderGenerator.Resources;

namespace StaticDataHeaderGenerator;

internal static class HeaderSeparatorValidator
{
    internal static void Validate(string recordFullName, IReadOnlyList<string> headers, string separator)
    {
        if (string.IsNullOrEmpty(separator))
        {
            return;
        }

        var conflicting = headers
            .Where(h => h.Contains(separator, StringComparison.Ordinal))
            .ToList();

        if (conflicting.Count == 0)
        {
            return;
        }

        throw new CliInputException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.HeaderContainsSeparator,
            recordFullName,
            ToVisible(separator),
            string.Join(", ", conflicting.Select(x => "'" + ToVisible(x) + "'"))));
    }

    // 탭과 줄바꿈은 문구에 넣으면 보이지 않으므로 --separator 에 적는 꼴(\t, \n, \r)로 바꾼다.
    private static string ToVisible(string text)
    {
        return text
            .Replace("\t", @"\t", StringComparison.Ordinal)
            .Replace("\n", @"\n", StringComparison.Ordinal)
            .Replace("\r", @"\r", StringComparison.Ordinal);
    }
}

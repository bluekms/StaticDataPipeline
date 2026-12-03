using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;

namespace UnitTest.LocalizationTests;

public partial class MessagesLocalizationTests
{
    private static readonly string[] SupportedCultures = ["ko"];

    public static IEnumerable<object[]> MessageTypes =>
    [
        ["Sdp.Resources.Messages", typeof(Sdp.Resources.Messages)],
        ["CLICommonLibrary.Resources.Messages", typeof(CLICommonLibrary.Logger)],
        ["ExcelColumnExtractor.Resources.Messages", typeof(ExcelColumnExtractor.Resources.Messages)],
        ["SchemaInfoScanner.Resources.Messages", typeof(SchemaInfoScanner.Resources.Messages)],
        ["StaticDataHeaderGenerator.Resources.Messages", typeof(StaticDataHeaderGenerator.Resources.Messages)],
    ];

    [Theory]
    [MemberData(nameof(MessageTypes))]
    public void AllDefaultKeysExist_InAllCultures(string resourceName, Type anchorType)
    {
        var rm = new ResourceManager(resourceName, anchorType.Assembly);
        var defaultSet = rm.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false)
            ?? throw new InvalidOperationException(FormattableString.Invariant(
                $"Default resource set not found for {resourceName}."));

        foreach (var culture in SupportedCultures)
        {
            var cultureSet = rm.GetResourceSet(CultureInfo.GetCultureInfo(culture), createIfNotExists: true, tryParents: false)
                ?? throw new InvalidOperationException(FormattableString.Invariant(
                    $"Resource set for '{culture}' not found in {resourceName}."));

            var missingKeys = new List<string>();
            foreach (DictionaryEntry entry in defaultSet)
            {
                var key = (string)entry.Key;
                if (cultureSet.GetString(key) is null)
                {
                    missingKeys.Add(key);
                }
            }

            Assert.Empty(missingKeys);
        }
    }

    [Theory]
    [MemberData(nameof(MessageTypes))]
    public void NoCultureOnlyKeys_InAllCultures(string resourceName, Type anchorType)
    {
        var rm = new ResourceManager(resourceName, anchorType.Assembly);
        var defaultSet = rm.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false)
            ?? throw new InvalidOperationException(FormattableString.Invariant(
                $"Default resource set not found for {resourceName}."));

        var defaultKeys = new HashSet<string>(defaultSet.Cast<DictionaryEntry>().Select(e => (string)e.Key));

        foreach (var culture in SupportedCultures)
        {
            var cultureSet = rm.GetResourceSet(CultureInfo.GetCultureInfo(culture), createIfNotExists: true, tryParents: false)
                ?? throw new InvalidOperationException(FormattableString.Invariant(
                    $"Resource set for '{culture}' not found in {resourceName}."));

            var extraKeys = cultureSet.Cast<DictionaryEntry>()
                .Select(e => (string)e.Key)
                .Where(k => !defaultKeys.Contains(k))
                .ToList();

            Assert.Empty(extraKeys);
        }
    }

    [Theory]
    [MemberData(nameof(MessageTypes))]
    public void PlaceholdersMatch_InAllCultures(string resourceName, Type anchorType)
    {
        var rm = new ResourceManager(resourceName, anchorType.Assembly);
        var defaultSet = rm.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false);
        if (defaultSet is null)
        {
            throw new InvalidOperationException(FormattableString.Invariant(
                $"{resourceName} 의 기본 리소스를 찾지 못했다."));
        }

        foreach (var culture in SupportedCultures)
        {
            var cultureInfo = CultureInfo.GetCultureInfo(culture);
            var cultureSet = rm.GetResourceSet(cultureInfo, createIfNotExists: true, tryParents: false);
            if (cultureSet is null)
            {
                throw new InvalidOperationException(FormattableString.Invariant(
                    $"{resourceName} 에서 '{culture}' 리소스를 찾지 못했다."));
            }

            var mismatchedKeys = new List<string>();
            foreach (DictionaryEntry entry in defaultSet)
            {
                var key = (string)entry.Key;
                var localized = cultureSet.GetString(key);
                if (localized is null)
                {
                    continue;
                }

                var defaultPlaceholders = PlaceholdersOf((string)entry.Value!);
                var localizedPlaceholders = PlaceholdersOf(localized);
                if (!defaultPlaceholders.SetEquals(localizedPlaceholders))
                {
                    mismatchedKeys.Add(key);
                }
            }

            Assert.Empty(mismatchedKeys);
        }
    }

    // {{ 와 }} 는 중괄호 글자라 자리 표시자로 세지 않는다.
    private static HashSet<string> PlaceholdersOf(string format)
    {
        var withoutEscapedBraces = format
            .Replace("{{", string.Empty, StringComparison.Ordinal)
            .Replace("}}", string.Empty, StringComparison.Ordinal);

        return PlaceholderPattern()
            .Matches(withoutEscapedBraces)
            .Select(x => x.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);
    }

    [GeneratedRegex(@"\{(\w+)[^}]*\}")]
    private static partial Regex PlaceholderPattern();
}

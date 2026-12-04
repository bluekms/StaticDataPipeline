using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;

namespace UnitTest.LocalizationTests;

public partial class MessagesLocalizationTests
{
    private const string ScannerResourceName = "SchemaInfoScanner.Resources.Messages";

    private static readonly string[] KoreanOnly = ["ko"];
    private static readonly string[] ToolCultures = ["ko", "ja", "zh-Hans"];

    // 스캐너에서 Sdp 를 고치는 사람이 보는 문구다. 영문과 한글만 두므로 다른 언어에는 없어야 한다.
    private static readonly HashSet<string> ScannerDeveloperOnlyKeys =
    [
        "ParseResultCountMismatch",
        "ParseResultParameterNotFound",
        "RecordNotNamedTypeSymbol",
        "RecordSchemaNotFound",
        "ExpectedRecordCollectionType",
        "NullStringAttributeNotFound",
        "ValueTypeMustBeRecordParameterSchema",
        "ValueRecordMustHaveOneKeyParameter",
        "StartIndexOutOfRange",
        "UnreachableCodeInCollect",
        "CannotValidateDuplicatesInNoneMode",
        "BeginKeyScopeOnlyInKeyOnlyMode",
        "NestedKeyScopesNotAllowed",
        "EndKeyScopeOnlyInKeyOnlyMode",
        "EndKeyScopeWithoutBeginKeyScope",
        "NoComponentsInKeyScope",
        "InvalidFullName",
        "RangeAttributeMustHaveTwoValues",
        "UnsupportedExpressionType",
        "AttributeHasNoProperty",
    ];

    public static IEnumerable<object[]> MessageTypes =>
    [
        ["Sdp.Resources.Messages", typeof(Sdp.Resources.Messages), KoreanOnly],
        ["CLICommonLibrary.Resources.Messages", typeof(CLICommonLibrary.Logger), ToolCultures],
        ["ExcelColumnExtractor.Resources.Messages", typeof(ExcelColumnExtractor.Resources.Messages), ToolCultures],
        [ScannerResourceName, typeof(SchemaInfoScanner.Resources.Messages), ToolCultures],
        [
            "StaticDataHeaderGenerator.Resources.Messages",
            typeof(StaticDataHeaderGenerator.Resources.Messages),
            ToolCultures,
        ],
    ];

    [Theory]
    [MemberData(nameof(MessageTypes))]
    public void AllDefaultKeysExist_InAllCultures(string resourceName, Type anchorType, string[] cultures)
    {
        var rm = new ResourceManager(resourceName, anchorType.Assembly);
        var defaultSet = rm.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false)
            ?? throw new InvalidOperationException(FormattableString.Invariant(
                $"Default resource set not found for {resourceName}."));

        foreach (var culture in cultures)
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

            var expectedMissing = new List<string>();
            if (culture != "ko" && resourceName == ScannerResourceName)
            {
                expectedMissing = ScannerDeveloperOnlyKeys.Order().ToList();
            }

            Assert.Equal(expectedMissing, missingKeys.Order());
        }
    }

    [Theory]
    [MemberData(nameof(MessageTypes))]
    public void NoCultureOnlyKeys_InAllCultures(string resourceName, Type anchorType, string[] cultures)
    {
        var rm = new ResourceManager(resourceName, anchorType.Assembly);
        var defaultSet = rm.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false)
            ?? throw new InvalidOperationException(FormattableString.Invariant(
                $"Default resource set not found for {resourceName}."));

        var defaultKeys = new HashSet<string>(defaultSet.Cast<DictionaryEntry>().Select(e => (string)e.Key));

        foreach (var culture in cultures)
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
    public void PlaceholdersMatch_InAllCultures(string resourceName, Type anchorType, string[] cultures)
    {
        var rm = new ResourceManager(resourceName, anchorType.Assembly);
        var defaultSet = rm.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false);
        if (defaultSet is null)
        {
            throw new InvalidOperationException(FormattableString.Invariant(
                $"{resourceName} 의 기본 리소스를 찾지 못했다."));
        }

        foreach (var culture in cultures)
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

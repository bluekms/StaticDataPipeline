using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Sdp.SourceGenerator;

namespace UnitTest.SourceGeneratorTests;

public partial class DiagnosticsLocalizationTests
{
    private const string ResourceName = "Sdp.SourceGenerator.Resources.Diagnostics";
    private const string NeutralLanguage = "en";
    private const string DescriptionSuffix = "Description";

    private static readonly string[] Languages = ["en", "ko", "ja", "zh-Hans", "zh-Hant"];

    [Theory]
    [InlineData("en")]
    [InlineData("ko")]
    [InlineData("ja")]
    [InlineData("zh-Hans")]
    [InlineData("zh-Hant")]
    public void EveryDescriptor_HasItsOwnTexts_InEveryLanguage(string language)
    {
        var texts = LoadTexts(language);
        var localizables = GetLocalizables();

        var missingKeys = localizables.Keys.Except(texts.Keys).Order().ToList();
        var unknownKeys = texts.Keys.Except(localizables.Keys).Order().ToList();

        Assert.Empty(missingKeys);
        Assert.Empty(unknownKeys);

        var culture = CultureInfo.GetCultureInfo(language);
        foreach (var localizable in localizables)
        {
            Assert.Equal(texts[localizable.Key], localizable.Value.ToString(culture));
        }
    }

    [Theory]
    [InlineData("ko")]
    [InlineData("ja")]
    [InlineData("zh-Hans")]
    [InlineData("zh-Hant")]
    public void Placeholders_AreTheSame_AsNeutralLanguage(string language)
    {
        var neutralTexts = LoadTexts(NeutralLanguage);
        var texts = LoadTexts(language);

        var mismatchedKeys = new List<string>();
        foreach (var neutral in neutralTexts)
        {
            if (!GetPlaceholders(neutral.Value).SetEquals(GetPlaceholders(texts[neutral.Key])))
            {
                mismatchedKeys.Add(neutral.Key);
            }
        }

        Assert.Empty(mismatchedKeys);
    }

    // 컴파일러 분석 규칙 RS1032 는 리소스에서 읽는 문구를 보지 못하므로 같은 규칙을 여기서 검사한다.
    [Theory]
    [InlineData("en")]
    [InlineData("ko")]
    [InlineData("ja")]
    [InlineData("zh-Hans")]
    [InlineData("zh-Hant")]
    public void Messages_EndWithPeriod_OnlyWhenMultiSentence(string language)
    {
        var texts = LoadTexts(language);
        var descriptionKeys = GetLocalizables().Keys
            .Where(key => key.EndsWith(DescriptionSuffix, StringComparison.Ordinal))
            .ToHashSet();

        var violatingKeys = new List<string>();
        foreach (var text in texts)
        {
            if (descriptionKeys.Contains(text.Key))
            {
                continue;
            }

            var isMultiSentence = InnerSentenceEndRegex().IsMatch(text.Value);
            var endsWithPeriod = text.Value.EndsWith('.') || text.Value.EndsWith('。');
            if (isMultiSentence != endsWithPeriod)
            {
                violatingKeys.Add(text.Key);
            }
        }

        Assert.Empty(violatingKeys);
    }

    [Theory]
    [InlineData("zh-TW", "zh-Hant")]
    [InlineData("zh-CN", "zh-Hans")]
    [InlineData("ko-KR", "ko")]
    [InlineData("ja-JP", "ja")]
    [InlineData("en-US", "en")]
    [InlineData("fr", "en")]
    public void Culture_FallsBack_ToClosestLanguage(string cultureName, string expectedLanguage)
    {
        var expected = LoadTexts(expectedLanguage)[nameof(SdpDiagnostics.RecordMustBePartial)];

        var actual = SdpDiagnostics.RecordMustBePartial.MessageFormat.ToString(CultureInfo.GetCultureInfo(cultureName));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Languages_HaveDifferentTexts()
    {
        var texts = Languages
            .Select(language => LoadTexts(language)[nameof(SdpDiagnostics.RecordMustBePartial)])
            .Distinct()
            .ToList();

        Assert.Equal(Languages.Length, texts.Count);
    }

    // 진단마다 문구는 필드 이름으로, 설명이 있으면 필드 이름에 Description 을 붙인 이름으로 리소스에 있어야 한다.
    private static Dictionary<string, LocalizableString> GetLocalizables()
    {
        var localizables = new Dictionary<string, LocalizableString>();
        var fields = typeof(SdpDiagnostics)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(DiagnosticDescriptor));
        foreach (var field in fields)
        {
            var descriptor = field.GetValue(null) as DiagnosticDescriptor;
            if (descriptor is null)
            {
                throw new InvalidOperationException(FormattableString.Invariant(
                    $"SdpDiagnostics.{field.Name} 의 값을 읽지 못했다."));
            }

            localizables.Add(field.Name, descriptor.MessageFormat);
            if (descriptor.Description is LocalizedDiagnosticMessage)
            {
                localizables.Add(field.Name + DescriptionSuffix, descriptor.Description);
            }
        }

        return localizables;
    }

    private static Dictionary<string, string> LoadTexts(string language)
    {
        var resourceName = ResourceName;
        if (language != NeutralLanguage)
        {
            resourceName = ResourceName + "." + language;
        }

        var manager = new ResourceManager(resourceName, typeof(SdpDiagnostics).Assembly);
        var resourceSet = manager.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false);
        if (resourceSet is null)
        {
            throw new InvalidOperationException(FormattableString.Invariant(
                $"'{resourceName}' 리소스를 Sdp.SourceGenerator 어셈블리에서 찾지 못했다."));
        }

        var texts = new Dictionary<string, string>();
        foreach (DictionaryEntry entry in resourceSet)
        {
            texts.Add((string)entry.Key, (string)entry.Value!);
        }

        return texts;
    }

    private static HashSet<string> GetPlaceholders(string text)
    {
        return PlaceholderRegex()
            .Matches(text)
            .Select(match => match.Value)
            .ToHashSet();
    }

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex PlaceholderRegex();

    // 문장을 끝내는 마침표 뒤에 글이 더 이어지면 두 문장 이상으로 본다.
    [GeneratedRegex(@"(\. |。).")]
    private static partial Regex InnerSentenceEndRegex();
}

using System.Globalization;
using System.Resources;
using Microsoft.CodeAnalysis;

namespace Sdp.SourceGenerator;

// 분석기 dll 은 하나만 배포되므로 언어별 문구를 위성 어셈블리가 아니라 이 어셈블리에 함께 넣고 직접 고른다.
internal sealed class LocalizedDiagnosticMessage(string key) : LocalizableString
{
    private const string BaseName = "Sdp.SourceGenerator.Resources.Diagnostics";

    private static readonly ResourceManager English = CreateManager(BaseName);

    private static readonly Dictionary<string, ResourceManager> Translations = new[] { "ko", "ja", "zh-Hans", "zh-Hant" }
        .ToDictionary(
            language => language,
            language => CreateManager(BaseName + "." + language),
            StringComparer.OrdinalIgnoreCase);

    private string Key { get; } = key;

    protected override string GetText(IFormatProvider? formatProvider)
    {
        var culture = formatProvider as CultureInfo;
        if (culture is null)
        {
            // 문화권을 받지 못하면 Roslyn 의 LocalizableResourceString 과 같이 현재 UI 문화권을 쓴다.
#pragma warning disable RS1035
            culture = CultureInfo.CurrentUICulture;
#pragma warning restore RS1035
        }

        return FindManager(culture).GetString(Key, CultureInfo.InvariantCulture);
    }

    protected override int GetHash()
    {
        return StringComparer.Ordinal.GetHashCode(Key);
    }

    protected override bool AreEqual(object? other)
    {
        var message = other as LocalizedDiagnosticMessage;
        if (message is null)
        {
            return false;
        }

        return message.Key == Key;
    }

    private static ResourceManager CreateManager(string baseName)
    {
        return new ResourceManager(baseName, typeof(LocalizedDiagnosticMessage).Assembly);
    }

    // zh-TW 는 zh-Hant, ko-KR 은 ko 처럼 부모 문화권을 따라 올라가 처음 만나는 언어를 쓰고, 없으면 영문을 쓴다.
    private static ResourceManager FindManager(CultureInfo culture)
    {
        for (var current = culture; current.Name.Length > 0; current = current.Parent)
        {
            var found = Translations.TryGetValue(current.Name, out var manager);
            if (found)
            {
                return manager;
            }
        }

        return English;
    }
}

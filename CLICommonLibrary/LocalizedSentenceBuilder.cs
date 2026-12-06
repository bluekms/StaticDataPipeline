using System.Globalization;
using System.Text;
using CLICommonLibrary.Resources;
using CommandLine;
using CommandLine.Text;

namespace CLICommonLibrary;

// CommandLineParser 가 도움말과 명령줄 인자 오류에 직접 적는 영문 문구를 현재 표시 언어의 문구로 바꾼다.
// 여기서 바꾸지 않는 문구(옵션 그룹, 사용 예, 함께 쓸 수 없는 옵션, 이름 없는 값의 오류 등)는 라이브러리의 영문 문구를 그대로 낸다.
public sealed class LocalizedSentenceBuilder(SentenceBuilder fallback) : SentenceBuilder
{
    public override Func<string> RequiredWord { get; } = () => Messages.HelpRequiredWord;

    public override Func<string> ErrorsHeadingText { get; } = () => Messages.HelpErrorsHeading;

    public override Func<string> UsageHeadingText { get; } = fallback.UsageHeadingText;

    public override Func<string> OptionGroupWord { get; } = fallback.OptionGroupWord;

    public override Func<bool, string> HelpCommandText { get; } = GetHelpCommandText;

    public override Func<bool, string> VersionCommandText { get; } = _ => Messages.HelpVersionText;

    public override Func<Error, string> FormatError { get; } = error => FormatErrorOrDefault(error, fallback);

    public override Func<IEnumerable<MutuallyExclusiveSetError>, string> FormatMutuallyExclusiveSetErrors { get; } =
        fallback.FormatMutuallyExclusiveSetErrors;

    // Main 이 인자를 읽기 전에 한 번 부른다. 여러 번 불러도 한 번만 바뀐다.
    public static void Install()
    {
        var current = Factory();
        if (current is LocalizedSentenceBuilder)
        {
            return;
        }

        Factory = () => new LocalizedSentenceBuilder(current);
    }

    private static string GetHelpCommandText(bool isOption)
    {
        if (isOption)
        {
            return Messages.HelpOptionText;
        }

        return Messages.HelpCommandText;
    }

    private static string FormatErrorOrDefault(Error error, SentenceBuilder fallback)
    {
        switch (error)
        {
            case MissingRequiredOptionError missing:
                return FormatNamedOrDefault(Messages.Composite.RequiredOptionMissing, missing, fallback);
            case UnknownOptionError unknown:
                return string.Format(CultureInfo.CurrentCulture, Messages.Composite.UnknownOption, unknown.Token);
            case BadFormatConversionError badFormat:
                return FormatNamedOrDefault(Messages.Composite.OptionValueCannotBeRead, badFormat, fallback);
            case RepeatedOptionError repeated:
                return FormatNamedOrDefault(Messages.Composite.OptionRepeated, repeated, fallback);
            case BadVerbSelectedError badVerb:
                return string.Format(CultureInfo.CurrentCulture, Messages.Composite.CommandNotFound, badVerb.Token);
            case NoVerbSelectedError:
                return Messages.NoCommandSelected;
            default:
                return fallback.FormatError(error);
        }
    }

    // 옵션 이름 없이 자리로 받는 값의 오류는 NameInfo 가 비어 있어 옵션 이름을 넣는 문구로 적을 수 없다.
    private static string FormatNamedOrDefault(CompositeFormat format, NamedError error, SentenceBuilder fallback)
    {
        var isPositionalValue = error.NameInfo.Equals(NameInfo.EmptyName);
        if (isPositionalValue)
        {
            return fallback.FormatError(error);
        }

        return string.Format(CultureInfo.CurrentCulture, format, error.NameInfo.NameText);
    }
}

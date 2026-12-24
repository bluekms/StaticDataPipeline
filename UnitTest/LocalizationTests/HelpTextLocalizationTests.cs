using System.Globalization;
using CLICommonLibrary;
using CommandLine;
using CommandLine.Text;
using StaticDataHeaderGenerator.ProgramOptions;

namespace UnitTest.LocalizationTests;

public class HelpTextLocalizationTests
{
    // 문구가 줄바꿈으로 잘리지 않게 도움말의 폭을 넉넉히 준다.
    private const int HelpWidth = 400;

    [Theory]
    [InlineData("en", "Path to the folder where CSV files are written", "Required.", "Display this help screen.", "Display version information.")]
    [InlineData("ko", "CSV 파일을 쓸 폴더의 경로", "필수.", "이 도움말을 표시합니다.", "버전 정보를 표시합니다.")]
    [InlineData("ja", "CSV ファイルを書き出すフォルダーのパス", "必須。", "このヘルプを表示します。", "バージョン情報を表示します。")]
    [InlineData("zh-Hans", "写入 CSV 文件的文件夹的路径", "必填。", "显示此帮助。", "显示版本信息。")]
    [InlineData("zh-Hant", "寫入 CSV 檔案的資料夾的路徑", "必填。", "顯示此說明。", "顯示版本資訊。")]
    [InlineData("zh-CN", "写入 CSV 文件的文件夹的路径", "必填。", "显示此帮助。", "显示版本信息。")]
    [InlineData("zh-TW", "寫入 CSV 檔案的資料夾的路徑", "必填。", "顯示此說明。", "顯示版本資訊。")]
    public void ExtractorHelp_ByLocale(
        string locale,
        string optionHelp,
        string requiredWord,
        string helpOptionText,
        string versionText)
    {
        var help = BuildHelp(locale, parser => parser.ParseArguments<ExcelColumnExtractor.ProgramOptions>(["--help"]));

        Assert.Contains(optionHelp, help, StringComparison.Ordinal);
        Assert.Contains(requiredWord, help, StringComparison.Ordinal);
        Assert.Contains(helpOptionText, help, StringComparison.Ordinal);
        Assert.Contains(versionText, help, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("en", "Generate the header of one record", "Generate the headers of all records with [StaticDataRecord]", "Display more information on a specific command.")]
    [InlineData("ko", "레코드 하나의 헤더를 생성", "[StaticDataRecord] 를 붙인 모든 레코드의 헤더를 생성", "명령 하나의 자세한 도움말을 표시합니다.")]
    [InlineData("ja", "レコード 1 つのヘッダーを生成", "[StaticDataRecord] を適用したすべてのレコードのヘッダーを生成", "特定のコマンドの詳しいヘルプを表示します。")]
    [InlineData("zh-Hans", "生成一个记录的表头", "生成所有使用 [StaticDataRecord] 的记录的表头", "显示特定命令的详细帮助。")]
    [InlineData("zh-Hant", "產生一個記錄的表頭", "產生所有套用了 [StaticDataRecord] 的記錄的表頭", "顯示特定命令的詳細說明。")]
    public void HeaderGeneratorCommandList_ByLocale(
        string locale,
        string verbHelp,
        string allVerbHelp,
        string helpCommandText)
    {
        var help = BuildHelp(
            locale,
            parser => parser.ParseArguments<GenerateHeaderOptions, GenerateAllHeaderOptions>(["--help"]));

        Assert.Contains(verbHelp, help, StringComparison.Ordinal);
        Assert.Contains(allVerbHelp, help, StringComparison.Ordinal);
        Assert.Contains(helpCommandText, help, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("en", "Header separator. Write a tab as \\t")]
    [InlineData("ko", "헤더 구분자. 탭은 \\t 로 적음")]
    [InlineData("ja", "ヘッダーの区切り文字。タブは \\t と記述")]
    [InlineData("zh-Hans", "表头分隔符。制表符写作 \\t")]
    [InlineData("zh-Hant", "表頭分隔符號。Tab 字元寫成 \\t")]
    public void HeaderGeneratorCommandHelp_ByLocale(string locale, string optionHelp)
    {
        var help = BuildHelp(
            locale,
            parser => parser.ParseArguments<GenerateHeaderOptions, GenerateAllHeaderOptions>(["header", "--help"]));

        Assert.Contains(optionHelp, help, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("en", "ERROR(S):", "Required option 'o, output-path' is missing.", "Option 'x' not found.")]
    [InlineData("ko", "오류:", "필수인 'o, output-path' 옵션을 지정하지 않았습니다.", "'x' 옵션을 찾을 수 없습니다.")]
    [InlineData("ja", "エラー:", "必須オプション 'o, output-path' が指定されていません。", "オプション 'x' が見つかりません。")]
    [InlineData("zh-Hans", "错误：", "未指定必填选项 'o, output-path'。", "找不到选项 'x'。")]
    [InlineData("zh-Hant", "錯誤：", "未指定必填選項 'o, output-path'。", "找不到選項 'x'。")]
    public void ExtractorArgumentErrors_ByLocale(string locale, string heading, string missing, string unknown)
    {
        var help = BuildHelp(locale, parser => parser.ParseArguments<ExcelColumnExtractor.ProgramOptions>(["-x"]));

        Assert.Contains(heading, help, StringComparison.Ordinal);
        Assert.Contains(missing, help, StringComparison.Ordinal);
        Assert.Contains(unknown, help, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("en", "Value of option 'm, min-log-level' cannot be read.", "Option 'o, output-path' is given more than once.")]
    [InlineData("ko", "'m, min-log-level' 옵션의 값을 읽을 수 없습니다.", "'o, output-path' 옵션을 여러 번 지정했습니다.")]
    [InlineData("ja", "オプション 'm, min-log-level' の値を読み取れません。", "オプション 'o, output-path' が複数回指定されています。")]
    [InlineData("zh-Hans", "无法读取选项 'm, min-log-level' 的值。", "选项 'o, output-path' 被指定了多次。")]
    [InlineData("zh-Hant", "無法讀取選項 'm, min-log-level' 的值。", "選項 'o, output-path' 指定了多次。")]
    public void ExtractorOptionValueErrors_ByLocale(string locale, string cannotBeRead, string repeated)
    {
        var cannotBeReadHelp = BuildExtractorHelp(locale, ["-m", "Loud"]);
        var repeatedHelp = BuildExtractorHelp(locale, ["-o", "a", "-o", "b"]);

        Assert.Contains(cannotBeRead, cannotBeReadHelp, StringComparison.Ordinal);
        Assert.Contains(repeated, repeatedHelp, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("en", "Command 'export' not found.", "No command given.")]
    [InlineData("ko", "'export' 명령을 찾을 수 없습니다.", "명령을 지정하지 않았습니다.")]
    [InlineData("ja", "コマンド 'export' が見つかりません。", "コマンドが指定されていません。")]
    [InlineData("zh-Hans", "找不到命令 'export'。", "未指定命令。")]
    [InlineData("zh-Hant", "找不到命令 'export'。", "未指定命令。")]
    public void HeaderGeneratorCommandErrors_ByLocale(string locale, string notFound, string notGiven)
    {
        var unknownCommandHelp = BuildHelp(
            locale,
            parser => parser.ParseArguments<GenerateHeaderOptions, GenerateAllHeaderOptions>(["export"]));
        var noCommandHelp = BuildHelp(
            locale,
            parser => parser.ParseArguments<GenerateHeaderOptions, GenerateAllHeaderOptions>([]));

        Assert.Contains(notFound, unknownCommandHelp, StringComparison.Ordinal);
        Assert.Contains(notGiven, noCommandHelp, StringComparison.Ordinal);
    }

    private static string BuildExtractorHelp(string locale, string[] args)
    {
        return BuildHelp(locale, parser => parser.ParseArguments<ExcelColumnExtractor.ProgramOptions>(args));
    }

    private static string BuildHelp<T>(string locale, Func<Parser, ParserResult<T>> parse)
    {
        LocalizedSentenceBuilder.Install();

        var savedCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
        try
        {
            using var parser = new Parser(settings => settings.HelpWriter = null);
            var result = parse(parser);

            return HelpText.AutoBuild(result, HelpWidth).ToString();
        }
        finally
        {
            CultureInfo.CurrentUICulture = savedCulture;
        }
    }
}

using CLICommonLibrary;
using CommandLine;
using StaticDataHeaderGenerator.OptionHandlers;
using StaticDataHeaderGenerator.ProgramOptions;

namespace StaticDataHeaderGenerator;

public class Program
{
    public static int Main(string[] args)
    {
        LocalizedSentenceBuilder.Install();

        try
        {
            return Parser.Default.ParseArguments<
                    GenerateHeaderOptions,
                    GenerateAllHeaderOptions>(args)
                .MapResult(
                    (GenerateHeaderOptions options) => GenerateHeaderHandler.Generate(options),
                    (GenerateAllHeaderOptions options) => GenerateAllHeaderHandler.Generate(options),
                    HandleParseError);
        }
        finally
        {
            Serilog.Log.CloseAndFlush();
        }
    }

    private static int HandleParseError(IEnumerable<Error> errors)
    {
        var errorList = errors.ToList();
        if (errorList.All(error => error is HelpRequestedError or HelpVerbRequestedError or VersionRequestedError))
        {
            return 0;
        }

        return 1;
    }
}

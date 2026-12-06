using CommandLine;
using Serilog.Events;
using StaticDataHeaderGenerator.Resources;
using CommonMessages = CLICommonLibrary.Resources.Messages;

namespace StaticDataHeaderGenerator.ProgramOptions;

[Verb("header", HelpText = nameof(Messages.VerbHeader), ResourceType = typeof(Messages))]
public class GenerateHeaderOptions
{
    [Option('r', "record-path", Required = true, HelpText = nameof(CommonMessages.OptionRecordPath), ResourceType = typeof(CommonMessages))]
    public string RecordCsPath { get; set; } = null!;

    [Option('n', "record-name", Required = true, HelpText = nameof(Messages.OptionRecordName), ResourceType = typeof(Messages))]
    public string RecordName { get; set; } = null!;

    [Option('s', "separator", Default = @"\t", Required = false, HelpText = nameof(Messages.OptionSeparator), ResourceType = typeof(Messages))]
    public string Separator { get; set; } = null!;

    [Option('o', "output-file", Required = false, HelpText = nameof(Messages.OptionOutputFile), ResourceType = typeof(Messages))]
    public string OutputFileName { get; set; } = null!;

    [Option('l', "log-path", Required = false, HelpText = nameof(CommonMessages.OptionLogPath), ResourceType = typeof(CommonMessages))]
    public string? LogPath { get; set; }

    [Option('m', "min-log-level", Default = LogEventLevel.Information, Required = false, HelpText = nameof(CommonMessages.OptionMinLogLevel), ResourceType = typeof(CommonMessages))]
    public LogEventLevel MinLogLevel { get; set; }
}

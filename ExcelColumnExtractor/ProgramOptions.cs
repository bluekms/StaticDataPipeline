using CommandLine;
using ExcelColumnExtractor.Resources;
using Serilog.Events;
using CommonMessages = CLICommonLibrary.Resources.Messages;

namespace ExcelColumnExtractor;

public sealed class ProgramOptions
{
    [Option('r', "record-path", Required = true, HelpText = nameof(CommonMessages.OptionRecordPath), ResourceType = typeof(CommonMessages))]
    public string RecordCsPath { get; set; } = null!;

    [Option('e', "excel-path", Required = true, HelpText = nameof(Messages.OptionExcelPath), ResourceType = typeof(Messages))]
    public string ExcelPath { get; set; } = null!;

    [Option('o', "output-path", Required = true, HelpText = nameof(Messages.OptionOutputPath), ResourceType = typeof(Messages))]
    public string OutputPath { get; set; } = null!;

    [Option('v', "version", Required = false, HelpText = nameof(Messages.OptionVersion), ResourceType = typeof(Messages))]
    public string? Version { get; set; }

    [Option('l', "log-path", Required = false, HelpText = nameof(CommonMessages.OptionLogPath), ResourceType = typeof(CommonMessages))]
    public string? LogPath { get; set; }

    [Option('m', "min-log-level", Required = false, Default = LogEventLevel.Information, HelpText = nameof(CommonMessages.OptionMinLogLevel), ResourceType = typeof(CommonMessages))]
    public LogEventLevel MinLogLevel { get; set; }

    [Option('f', "force", Required = false, Default = false, HelpText = nameof(Messages.OptionForce), ResourceType = typeof(Messages))]
    public bool Force { get; set; }

    [Option('s', "start-cell", Required = false, HelpText = nameof(Messages.OptionStartCell), ResourceType = typeof(Messages))]
    public string? StartCell { get; set; }
}

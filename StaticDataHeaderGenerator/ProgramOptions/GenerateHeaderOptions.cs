using CommandLine;
using Serilog.Events;

namespace StaticDataHeaderGenerator.ProgramOptions;

[Verb("header", HelpText = "Generate StaticData Header Names")]
public class GenerateHeaderOptions
{
    [Option('r', "record-path", Required = true, HelpText = "C# 레코드 파일 경로")]
    public string RecordCsPath { get; set; } = null!;

    [Option('n', "record-name", Required = true, HelpText = "레코드 이름")]
    public string RecordName { get; set; } = null!;

    [Option('s', "separator", Default = "\t", Required = false, HelpText = "헤더 구분자. 기본값: Tab")]
    public string Separator { get; set; } = null!;

    [Option('o', "output-file", Required = false, HelpText = "헤더 이름 파일 출력 경로. 없다면 콘솔에 출력")]
    public string OutputFileName { get; set; } = null!;

    [Option('l', "log-path", Required = false, HelpText = "로그 파일 경로")]
    public string? LogPath { get; set; }

    [Option('m', "min-log-level", Default = LogEventLevel.Information, Required = false, HelpText = "최소 로그 레벨 (Verbose, Debug, Information, Warning, Error, Fatal)")]
    public LogEventLevel MinLogLevel { get; set; }
}

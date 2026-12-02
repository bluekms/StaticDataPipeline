using CommandLine;
using Serilog.Events;

namespace ExcelColumnExtractor;

public sealed class ProgramOptions
{
    [Option('r', "record-path", Required = true, HelpText = "레코드를 선언한 C# 파일이나 그 파일이 든 폴더의 경로")]
    public string RecordCsPath { get; set; } = null!;

    [Option('e', "excel-path", Required = true, HelpText = "Excel 파일이나 Excel 파일이 든 폴더의 경로")]
    public string ExcelPath { get; set; } = null!;

    [Option('o', "output-path", Required = true, HelpText = "CSV 파일을 쓸 폴더의 경로")]
    public string OutputPath { get; set; } = null!;

    [Option('v', "version", Required = false, HelpText = "출력 폴더 아래에 만들 하위 폴더 이름. 지정하면 CSV 파일을 그 폴더에 쓴다")]
    public string? Version { get; set; }

    [Option('l', "log-path", Required = false, HelpText = "로그 파일(log.txt)을 쓸 폴더의 경로. 생략하면 콘솔에만 출력")]
    public string? LogPath { get; set; }

    [Option('m', "min-log-level", Required = false, Default = LogEventLevel.Information, HelpText = "최소 로그 레벨 (Verbose, Debug, Information, Warning, Error, Fatal)")]
    public LogEventLevel MinLogLevel { get; set; }

    [Option('f', "force", Required = false, Default = false, HelpText = "--version 으로 지정한 폴더에 파일이 이미 있어도 덮어씀")]
    public bool Force { get; set; }

    [Option('s', "start-cell", Required = false, HelpText = "헤더 시작 셀 주소 (예: A1, C7). 생략하면 A1")]
    public string? StartCell { get; set; }
}

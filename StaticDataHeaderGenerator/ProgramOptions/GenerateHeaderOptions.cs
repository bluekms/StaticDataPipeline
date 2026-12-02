using CommandLine;
using Serilog.Events;

namespace StaticDataHeaderGenerator.ProgramOptions;

[Verb("header", HelpText = "레코드 하나의 헤더를 생성")]
public class GenerateHeaderOptions
{
    [Option('r', "record-path", Required = true, HelpText = "레코드를 선언한 C# 파일이나 그 파일이 든 폴더의 경로")]
    public string RecordCsPath { get; set; } = null!;

    [Option('n', "record-name", Required = true, HelpText = "헤더를 생성할 레코드의 이름. 이름이 겹치면 네임스페이스를 포함한 전체 이름")]
    public string RecordName { get; set; } = null!;

    [Option('s', "separator", Default = @"\t", Required = false, HelpText = @"헤더 구분자. 탭은 \t 로 적는다")]
    public string Separator { get; set; } = null!;

    [Option('o', "output-file", Required = false, HelpText = "헤더를 쓸 파일의 경로. 확장자를 생략하면 .md. 생략하면 콘솔에만 출력")]
    public string OutputFileName { get; set; } = null!;

    [Option('l', "log-path", Required = false, HelpText = "로그 파일(log.txt)을 쓸 폴더의 경로. 생략하면 콘솔에만 출력")]
    public string? LogPath { get; set; }

    [Option('m', "min-log-level", Default = LogEventLevel.Information, Required = false, HelpText = "최소 로그 레벨 (Verbose, Debug, Information, Warning, Error, Fatal)")]
    public LogEventLevel MinLogLevel { get; set; }
}

namespace ScenarioTest.Support;

public sealed record CliResult(int ExitCode, IReadOnlyList<string> LogLines)
{
    public List<string> Errors { get; } = Lines(LogLines, "[Error]");

    // 실패했을 때 끝에 한 번 나오는 요약 줄을 뺀 오류 줄
    public List<string> CauseErrors { get; } = Lines(LogLines, "[Error]")
        .Where(x => !x.Contains("Extraction failed for ", StringComparison.Ordinal))
        .ToList();

    public List<string> Warnings { get; } = Lines(LogLines, "[Warning]");

    public List<string> InformationLines { get; } = Lines(LogLines, "[Information]");

    public string AllText { get; } = string.Join(Environment.NewLine, LogLines);

    private static List<string> Lines(IReadOnlyList<string> logLines, string levelToken)
    {
        return logLines.Where(x => x.Contains(levelToken, StringComparison.Ordinal)).ToList();
    }
}

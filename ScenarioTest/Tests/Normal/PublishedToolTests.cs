using System.Diagnostics;
using System.Runtime.InteropServices;
using ScenarioTest.Support;

namespace ScenarioTest.Tests.Normal;

// 릴리스 워크플로와 같은 명령으로 게시한 실행 파일 하나만 빈 폴더로 옮겨 실행한다.
// 다른 시나리오는 테스트 프로세스 안에서 Program.Main 을 불러서 단일 파일로 묶였을 때만 나는 문제를 보지 못한다.
public class PublishedToolTests
{
    private static readonly TimeSpan PublishTimeout = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan RunTimeout = TimeSpan.FromMinutes(2);

    [Fact]
    public void PublishedExtractor_AloneInFolder_ExtractsSchool()
    {
        using var workspace = new ScenarioWorkspace();
        var tool = PublishAlone(workspace, "ExcelColumnExtractor");

        string[] args =
        [
            "-r",
            workspace.RecordsSchool,
            "-e",
            workspace.ExcelSchool,
            "-o",
            workspace.CsvSchool,
            "-s",
            "B3",
        ];
        var run = Run(workspace, tool, args, RunTimeout);

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.Equal(11, Directory.GetFiles(workspace.CsvSchool, "*.csv").Length);
    }

    [Fact]
    public void PublishedHeaderGenerator_AloneInFolder_WritesSchoolHeaders()
    {
        using var workspace = new ScenarioWorkspace();
        var tool = PublishAlone(workspace, "StaticDataHeaderGenerator");
        var headersPath = Path.Combine(workspace.Root, "headers", "AllHeaders.School.md");

        var run = Run(workspace, tool, ["all-header", "-r", workspace.RecordsSchool, "-o", headersPath], RunTimeout);

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.Contains("StudentRecord", File.ReadAllText(headersPath), StringComparison.Ordinal);
    }

    private static string PublishAlone(ScenarioWorkspace workspace, string project)
    {
        var publishDir = Path.Combine(workspace.Root, "publish", project);
        string[] args =
        [
            "publish",
            Path.Combine(RepositoryRoot(), project),
            "-c",
            "Release",
            "-r",
            RuntimeInformation.RuntimeIdentifier,
            "-o",
            publishDir,
            "-nologo",
            "-v",
            "q",

            // 빌드 서버가 남으면 출력 파이프를 쥐고 있어 게시가 끝나도 출력을 읽는 쪽이 끝나지 않는다.
            "--disable-build-servers",
        ];
        var publish = Run(workspace, "dotnet", args, PublishTimeout);
        Assert.True(publish.ExitCode == 0, publish.Output);

        var fileName = project;
        if (OperatingSystem.IsWindows())
        {
            fileName += ".exe";
        }

        var aloneDir = Path.Combine(workspace.Root, "alone", project);
        Directory.CreateDirectory(aloneDir);
        var alonePath = Path.Combine(aloneDir, fileName);
        File.Copy(Path.Combine(publishDir, fileName), alonePath);

        return alonePath;
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var solutionPath = Path.Combine(directory.FullName, "StaticDataPipeline.sln");
            if (File.Exists(solutionPath))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(FormattableString.Invariant(
            $"'{AppContext.BaseDirectory}' 의 위쪽에서 StaticDataPipeline.sln 을 찾지 못했다."));
    }

    private static ToolRun Run(ScenarioWorkspace workspace, string fileName, string[] args, TimeSpan timeout)
    {
        var startInfo = new ProcessStartInfo(fileName)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = workspace.Root,
        };
        foreach (var arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        // 단일 파일이 처음 실행될 때 런타임을 푸는 폴더다. 작업 폴더 안에 두어 테스트가 끝나면 함께 지워지게 한다.
        startInfo.Environment["DOTNET_BUNDLE_EXTRACT_BASE_DIR"] = Path.Combine(workspace.Root, "extract");

        using var process = new Process { StartInfo = startInfo };
        process.Start();
        var standardOutput = process.StandardOutput.ReadToEndAsync();
        var standardError = process.StandardError.ReadToEndAsync();
        var exited = process.WaitForExit(timeout);
        if (!exited)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException(FormattableString.Invariant($"'{fileName}' 이 {timeout} 안에 끝나지 않았다."));
        }

        process.WaitForExit();

        return new ToolRun(process.ExitCode, standardOutput.Result + standardError.Result);
    }

    private sealed record ToolRun(int ExitCode, string Output);
}

using System.Diagnostics;
using System.Globalization;
using CLICommonLibrary;
using CommandLine;
using ExcelColumnExtractor.Aggregator;
using ExcelColumnExtractor.Checkers;
using ExcelColumnExtractor.Exceptions;
using ExcelColumnExtractor.Resources;
using ExcelColumnExtractor.Scanners;
using ExcelColumnExtractor.Writers;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Extensions;
using Sdp.Attributes;

namespace ExcelColumnExtractor;

public class Program
{
    public static int Main(string[] args)
    {
        LocalizedSentenceBuilder.Install();

        try
        {
            return Parser.Default.ParseArguments<ProgramOptions>(args)
                .MapResult(RunAndReport, HandleParseErrors);
        }
        finally
        {
            Serilog.Log.CloseAndFlush();
        }
    }

    private static int RunAndReport(ProgramOptions options)
    {
        var logger = string.IsNullOrEmpty(options.LogPath)
            ? Logger.CreateLoggerWithoutFile<Program>(options.MinLogLevel)
            : Logger.CreateLogger<Program>(options.MinLogLevel, options.LogPath);

        try
        {
            Run(options, logger);

            return 0;
        }
        catch (ExtractionException e)
        {
            // 레코드별 원인은 Run 이 이미 Error 로 남겼다.
            var failedRecordCount = e.Failures
                .Select(x => x.RecordSchema)
                .Distinct()
                .Count();
            var failedMessage = string.Format(CultureInfo.CurrentCulture, Messages.Composite.ExtractionFailed, failedRecordCount);
            LogError(logger, failedMessage, null);

            return 1;
        }
        catch (CliInputException e)
        {
            LogError(logger, e.Message, null);

            return 1;
        }
        catch (Exception e)
        {
            LogError(logger, e.Message, e);

            return 1;
        }
    }

    internal static void Run(ProgramOptions options, ILogger<Program> logger)
    {
        EnsureInputPathExists(options.RecordCsPath, "record-path");
        EnsureInputPathExists(options.ExcelPath, "excel-path");
        EnsureExcelFileIsXlsx(options.ExcelPath);

        var beforeCsState = FolderStateScanner.Scan(options.RecordCsPath, ".cs");
        var beforeExcelState = FolderStateScanner.Scan(options.ExcelPath, ".xls", ".xlsx");

        var totalSw = Stopwatch.StartNew();
        var sw = Stopwatch.StartNew();
        var catalogs = RecordScanner.Scan(options.RecordCsPath, logger);
        LogTrace(logger, sw.Elapsed.TotalMilliseconds, nameof(RecordScanner), null);

        sw.Restart();
        var sheetNameMap = SheetNameScanner.Scan(options.ExcelPath, logger);
        LogTrace(logger, sw.Elapsed.TotalMilliseconds, nameof(SheetNameScanner), null);

        var failures = new List<ExtractionException.Failure>();
        var requiredHeaderMap = RequiredHeadersChecker.Check(catalogs.RecordSchemaCatalog, sheetNameMap, options.StartCell, logger, failures);
        LogTrace(logger, sw.Elapsed.TotalMilliseconds, nameof(RequiredHeadersChecker), null);

        sw.Restart();
        var recordsWithoutHeaders = failures
            .Select(x => x.RecordSchema)
            .ToHashSet();
        var recordsWithHeaders = catalogs.RecordSchemaCatalog.StaticDataRecordSchemata
            .Where(x => !recordsWithoutHeaders.Contains(x))
            .ToList();
        var extractedTableMap = BodyColumnAggregator.Aggregate(
            recordsWithHeaders,
            sheetNameMap,
            requiredHeaderMap,
            logger,
            failures);
        LogTrace(logger, sw.Elapsed.TotalMilliseconds, nameof(BodyColumnAggregator), null);

        sw.Restart();

        var rowsWithUnreadableKey = new HashSet<BodyColumnAggregator.ExtractedRow>();
        DataBodyChecker.Check(catalogs, extractedTableMap, logger, failures, rowsWithUnreadableKey);
        LogTrace(logger, sw.Elapsed.TotalMilliseconds, nameof(DataBodyChecker), null);

        sw.Restart();
        KeyDuplicateChecker.Check(catalogs, extractedTableMap, logger, failures, rowsWithUnreadableKey);
        LogTrace(logger, sw.Elapsed.TotalMilliseconds, nameof(KeyDuplicateChecker), null);

        if (failures.Count > 0)
        {
            LogFailures(failures, logger);

            throw new ExtractionException(failures);
        }

        // TODO BodyChecker 결과로 외래 키를 체크해줄 수 있을까?
        sw.Restart();
        CsvWriter.Write(
            EnsureOutputDirectory(options),
            extractedTableMap);
        LogTrace(logger, sw.Elapsed.TotalMilliseconds, nameof(CsvWriter), null);

        sw.Restart();
        var afterCsState = FolderStateScanner.Scan(options.RecordCsPath, ".cs");
        var afterExcelState = FolderStateScanner.Scan(options.ExcelPath, ".xls", ".xlsx");

        FolderUpdateChecker.Check(beforeCsState, afterCsState, logger);
        FolderUpdateChecker.Check(beforeExcelState, afterExcelState, logger);

        LogTrace(logger, sw.Elapsed.TotalMilliseconds, nameof(FolderStateScanner), null);
        var completedMessage = string.Format(CultureInfo.CurrentCulture, Messages.Composite.ExtractionCompleted, totalSw.ElapsedMilliseconds);
        LogInformation(logger, completedMessage, null);
    }

    // OrderBy 는 순서가 같은 항목의 자리를 바꾸지 않으므로 한 시트 안에서는 검사기가 넣은 순서(셀 오류는 행, 컬럼 순이고 키 중복은 그 뒤)가 남는다.
    private static void LogFailures(List<ExtractionException.Failure> failures, ILogger<Program> logger)
    {
        var sortedFailures = failures
            .OrderBy(x => x.RecordSchema.GetAttributeValue<StaticDataRecordAttribute, string>(0), StringComparer.Ordinal)
            .ThenBy(x => x.RecordSchema.GetAttributeValue<StaticDataRecordAttribute, string>(1), StringComparer.Ordinal)
            .ThenBy(x => x.RecordSchema.RecordName.FullName, StringComparer.Ordinal)
            .ToList();

        var loggedWorkbookFailures = new HashSet<Exception>();
        foreach (var failure in sortedFailures)
        {
            if (!failure.IsWorkbookFailure)
            {
                var exceptionForLog = InputFailure.ExceptionForLog(failure.Cause);
                LogError(logger, RecordErrorLine.Format(failure.RecordSchema, failure.Cause.Message), exceptionForLog);
                continue;
            }

            // Excel 파일이 없다는 오류는 그 파일을 읽는 레코드가 모두 같은 예외를 가진다. 한 번만 알린다.
            var isFirstRecordOfWorkbook = loggedWorkbookFailures.Add(failure.Cause);
            if (isFirstRecordOfWorkbook)
            {
                LogError(logger, failure.Cause.Message, null);
            }
        }
    }

    private static void EnsureInputPathExists(string path, string optionName)
    {
        if (File.Exists(path) || Directory.Exists(path))
        {
            return;
        }

        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.OptionPathNotExist, optionName, Path.GetFullPath(path));

        throw new CliInputException(message);
    }

    // 수식 검사가 xlsx 안의 XML 을 직접 읽어 xls 는 검사할 수 없다. 폴더를 줄 때도 SheetNameScanner 가 같은 규칙으로 고른다.
    private static void EnsureExcelFileIsXlsx(string excelPath)
    {
        if (!File.Exists(excelPath))
        {
            return;
        }

        var fullPath = Path.GetFullPath(excelPath);
        if (SheetNameScanner.HasXlsxExtension(fullPath))
        {
            return;
        }

        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.ExcelFileMustBeXlsx, fullPath);

        throw new CliInputException(message);
    }

    private static string EnsureOutputDirectory(ProgramOptions options)
    {
        var path = string.IsNullOrEmpty(options.Version)
            ? options.OutputPath
            : Path.Combine(options.OutputPath, options.Version);

        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }

        if (!string.IsNullOrEmpty(options.Version) && !options.Force)
        {
            var fileCount = Directory.GetFiles(path).Length;
            if (fileCount > 0)
            {
                throw new CliInputException(string.Format(
                    CultureInfo.CurrentCulture,
                    Messages.Composite.DirectoryAlreadyHasFiles,
                    fileCount,
                    Path.GetFullPath(path)));
            }
        }

        return path;
    }

    private static int HandleParseErrors(IEnumerable<Error> errors)
    {
        var errorList = errors.ToList();
        if (errorList.All(error => error is HelpRequestedError or HelpVerbRequestedError or VersionRequestedError))
        {
            return 0;
        }

        return 1;
    }

    private static readonly Action<ILogger, double, string, Exception?> LogTrace =
        LoggerMessage.Define<double, string>(LogLevel.Trace, new EventId(0, nameof(LogTrace)), "Complete({Ms:00.0000}ms) {Work}");

    private static readonly Action<ILogger, string, Exception?> LogInformation =
        LoggerMessage.Define<string>(LogLevel.Information, new EventId(0, nameof(LogInformation)), "{Message}");

    private static readonly Action<ILogger, string, Exception?> LogError =
        LoggerMessage.Define<string>(LogLevel.Error, new EventId(0, nameof(LogError)), "{Message}");
}

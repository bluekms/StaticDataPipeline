using System.Globalization;
using ExcelColumnExtractor.Mappings;
using ExcelColumnExtractor.NameObjects;
using ExcelColumnExtractor.Resources;
using ExcelDataReader;
using Microsoft.Extensions.Logging;

namespace ExcelColumnExtractor.Scanners;

public static class SheetNameScanner
{
    public static ExcelSheetNameMap Scan(string excelPath, ILogger logger)
    {
        var sheetNames = new Dictionary<string, ExcelSheetName>();

        if (File.Exists(excelPath))
        {
            foreach (var sheetName in OnScan(excelPath, logger))
            {
                sheetNames.Add(sheetName.FullName, sheetName);
            }
        }
        else if (Directory.Exists(excelPath))
        {
            var files = Directory.GetFiles(excelPath)
                .Where(HasXlsxExtension)
                .Where(x => !Path.GetFileName(x).StartsWith("~$", StringComparison.Ordinal));

            foreach (var file in files)
            {
                foreach (var sheetName in OnScan(file, logger))
                {
                    sheetNames.Add(sheetName.FullName, sheetName);
                }
            }
        }
        else
        {
            throw new ArgumentException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.FileOrDirectoryNotExist,
                excelPath));
        }

        return new(sheetNames);
    }

    // Directory.GetFiles 의 "*.xlsx" 패턴은 Linux 에서 대소문자를 가려 .XLSX 를 건너뛴다.
    public static bool HasXlsxExtension(string filePath)
    {
        var extension = Path.GetExtension(filePath);

        return string.Equals(extension, ".xlsx", StringComparison.OrdinalIgnoreCase);
    }

    private static List<ExcelSheetName> OnScan(string filePath, ILogger logger)
    {
        var sheetNames = new List<ExcelSheetName>();

        using var loader = new LockedFileStreamOpener(filePath);
        if (loader.IsTemp)
        {
            var lastWriteTime = File.GetLastWriteTime(filePath);
            var msg = string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.FileAlreadyOpen,
                Path.GetFileName(filePath),
                lastWriteTime);
            LogInformation(logger, msg, null);
        }

        using var reader = ExcelReaderFactory.CreateReader(loader.Stream);
        do
        {
            var isHidden = reader.VisibleState is { } visibleState &&
                           !string.Equals(visibleState, "visible", StringComparison.OrdinalIgnoreCase);
            sheetNames.Add(new(filePath, reader.Name, isHidden));
        }
        while (reader.NextResult());

        return sheetNames;
    }

    private static readonly Action<ILogger, string, Exception?> LogInformation =
        LoggerMessage.Define<string>(LogLevel.Information, new EventId(0, nameof(LogInformation)), "{Message}");
}

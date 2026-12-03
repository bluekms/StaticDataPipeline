using System.Globalization;
using CLICommonLibrary;
using ExcelColumnExtractor.Mappings;
using ExcelColumnExtractor.NameObjects;
using ExcelColumnExtractor.Resources;
using ExcelDataReader;
using Microsoft.Extensions.Logging;

namespace ExcelColumnExtractor.Scanners;

public static class SheetNameScanner
{
    private static readonly byte[] ZipSignature = [0x50, 0x4B, 0x03, 0x04];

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

        EnsureZipContent(filePath, loader.Stream);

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

    // xlsx 는 zip 이다. 이름만 xlsx 인 xls 는 ExcelDataReader 가 읽어 버려, 수식 검사가 zip 으로 열 때에야 레코드마다 예외로 드러난다.
    // 암호가 걸린 xlsx 도 zip 이 아니라 xls 와 같은 컨테이너로 저장된다.
    private static void EnsureZipContent(string filePath, Stream stream)
    {
        var header = new byte[ZipSignature.Length];
        var readCount = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
        stream.Position = 0;
        if (readCount == header.Length && header.AsSpan().SequenceEqual(ZipSignature))
        {
            return;
        }

        var fileName = Path.GetFileName(filePath);
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.ExcelFileContentNotXlsx, fileName);

        throw new CliInputException(message);
    }

    private static readonly Action<ILogger, string, Exception?> LogInformation =
        LoggerMessage.Define<string>(LogLevel.Information, new EventId(0, nameof(LogInformation)), "{Message}");
}

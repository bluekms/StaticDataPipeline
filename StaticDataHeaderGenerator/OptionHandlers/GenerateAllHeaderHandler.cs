using System.Globalization;
using System.Text;
using CLICommonLibrary;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Extensions;
using Sdp.Attributes;
using StaticDataHeaderGenerator.ProgramOptions;
using StaticDataHeaderGenerator.Resources;

namespace StaticDataHeaderGenerator.OptionHandlers;

public class GenerateAllHeaderHandler
{
    public static int Generate(GenerateAllHeaderOptions options)
    {
        var logger = string.IsNullOrEmpty(options.LogPath)
            ? Logger.CreateLoggerWithoutFile<Program>(options.MinLogLevel)
            : Logger.CreateLogger<Program>(options.MinLogLevel, options.LogPath);

        try
        {
            Run(options, logger);

            return 0;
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

    internal static void Run(GenerateAllHeaderOptions options, ILogger logger)
    {
        LogInformation(logger, Messages.GeneratingHeaderFile, null);

        var catalogs = RecordScanner.Scan(options.RecordCsPath, logger);
        var separator = GenerateHeaderHandler.ResolveSeparator(options.Separator);
        var sb = new StringBuilder();
        sb.AppendLine("# StaticDataHeaderGenerator Results");
        sb.AppendLine();

        foreach (var targetRecordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            var headers = RecordFlattener.Flatten(
                targetRecordSchema,
                catalogs.RecordSchemaCatalog,
                logger);

            HeaderSeparatorValidator.Validate(targetRecordSchema.RecordName.FullName, headers, separator);

            var excelFileName = targetRecordSchema.GetAttributeValue<StaticDataRecordAttribute, string>(0);
            var sheetName = targetRecordSchema.GetAttributeValue<StaticDataRecordAttribute, string>(1);

            sb.AppendLine(FormattableString.Invariant($"## {targetRecordSchema.RecordName.FullName}"));
            sb.AppendLine(FormattableString.Invariant($"- Excel File: `{excelFileName}.xlsx`"));
            sb.AppendLine(FormattableString.Invariant($"- Sheet Name: `{sheetName}`"));
            sb.AppendLine();

            sb.AppendLine("### Headers (List)");
            foreach (var header in headers)
            {
                sb.AppendLine(FormattableString.Invariant($"- {header}"));
            }

            sb.AppendLine();

            sb.AppendLine(HeaderSectionTitle.Resolve(separator));
            sb.AppendLine("```");
            sb.AppendLine(string.Join(separator, headers));
            sb.AppendLine("```");
            sb.AppendLine();

            var msg = string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.HeadersGenerated,
                targetRecordSchema.RecordName.FullName);
            LogInformation(logger, msg, null);
        }

        if (string.IsNullOrEmpty(options.OutputFileName))
        {
            LogInformation(logger, FormattableString.Invariant($"\n{sb}\n"), null);
        }
        else
        {
            var outputFileName = GenerateHeaderHandler.ResolveOutputFileName(options.OutputFileName);

            var directoryName = Path.GetDirectoryName(outputFileName);
            if (!string.IsNullOrEmpty(directoryName) && !Directory.Exists(directoryName))
            {
                Directory.CreateDirectory(directoryName);
            }

            File.WriteAllText(outputFileName, sb.ToString());

            var savedMsg = string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.HeaderFileSaved,
                outputFileName);
            LogInformation(logger, savedMsg, null);
        }
    }

    public static async Task<int> GenerateAsync(GenerateAllHeaderOptions options, CancellationToken cancellationToken = default)
    {
        var logger = string.IsNullOrEmpty(options.LogPath)
            ? Logger.CreateLoggerWithoutFile<Program>(options.MinLogLevel)
            : Logger.CreateLogger<Program>(options.MinLogLevel, options.LogPath);

        try
        {
            await RunAsync(options, logger, cancellationToken);

            return 0;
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

    internal static async Task RunAsync(GenerateAllHeaderOptions options, ILogger logger, CancellationToken cancellationToken)
    {
        LogInformation(logger, Messages.GeneratingHeaderFile, null);

        var catalogs = await RecordScanner.ScanAsync(options.RecordCsPath, logger, cancellationToken);
        var separator = GenerateHeaderHandler.ResolveSeparator(options.Separator);
        var sb = new StringBuilder();
        sb.AppendLine("# StaticDataHeaderGenerator Results");
        sb.AppendLine();

        foreach (var targetRecordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            var headers = RecordFlattener.Flatten(
                targetRecordSchema,
                catalogs.RecordSchemaCatalog,
                logger);

            HeaderSeparatorValidator.Validate(targetRecordSchema.RecordName.FullName, headers, separator);

            var excelFileName = targetRecordSchema.GetAttributeValue<StaticDataRecordAttribute, string>(0);
            var sheetName = targetRecordSchema.GetAttributeValue<StaticDataRecordAttribute, string>(1);

            sb.AppendLine(FormattableString.Invariant($"## {targetRecordSchema.RecordName.FullName}"));
            sb.AppendLine(FormattableString.Invariant($"- Excel File: `{excelFileName}.xlsx`"));
            sb.AppendLine(FormattableString.Invariant($"- Sheet Name: `{sheetName}`"));
            sb.AppendLine();

            sb.AppendLine("### Headers (List)");
            foreach (var header in headers)
            {
                sb.AppendLine(FormattableString.Invariant($"- {header}"));
            }

            sb.AppendLine();

            sb.AppendLine(HeaderSectionTitle.Resolve(separator));
            sb.AppendLine("```");
            sb.AppendLine(string.Join(separator, headers));
            sb.AppendLine("```");
            sb.AppendLine();

            var msg = string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.HeadersGenerated,
                targetRecordSchema.RecordName.FullName);
            LogInformation(logger, msg, null);
        }

        if (string.IsNullOrEmpty(options.OutputFileName))
        {
            LogInformation(logger, FormattableString.Invariant($"\n{sb}\n"), null);
        }
        else
        {
            var outputFileName = GenerateHeaderHandler.ResolveOutputFileName(options.OutputFileName);

            var directoryName = Path.GetDirectoryName(outputFileName);
            if (!string.IsNullOrEmpty(directoryName) && !Directory.Exists(directoryName))
            {
                Directory.CreateDirectory(directoryName);
            }

            await File.WriteAllTextAsync(outputFileName, sb.ToString(), cancellationToken);

            var savedMsg = string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.HeaderFileSaved,
                outputFileName);
            LogInformation(logger, savedMsg, null);
        }
    }

    private static readonly Action<ILogger, string, Exception?> LogInformation =
        LoggerMessage.Define<string>(LogLevel.Information, new EventId(0, nameof(LogInformation)), "{Message}");

    private static readonly Action<ILogger, string, Exception?> LogError =
        LoggerMessage.Define<string>(LogLevel.Error, new EventId(0, nameof(LogError)), "{Message}");
}

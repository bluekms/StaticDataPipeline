using System.Globalization;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Collectors;
using SchemaInfoScanner.Exceptions;
using SchemaInfoScanner.Resources;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.RecordScanTests;

public class RecordComplianceCheckerTests(ITestOutputHelper testOutputHelper)
{
    // language=C#
    private const string SeveralViolations =
        """
        using System.Collections.Immutable;
        using Sdp.Attributes;

        public sealed record Subject(int Code, string Title);

        [StaticDataRecord("Invalid", "Students")]
        public sealed partial record StudentRecord(
            [Key] int Id,
            [Key] string Name,
            [GreaterThan("Missing")] int Min,
            [LessThan("Absent")] int Max,
            [ColumnName("a,b")] string Memo);

        [StaticDataRecord("Invalid", "Teachers")]
        public sealed partial record TeacherRecord(
            [Key] int Id,
            [ColumnName("c,d")] string Name,
            [SingleColumnCollection(",")] ImmutableArray<Subject> Subjects);
        """;

    [Fact]
    public void TryCheck_SeveralViolations_LogsOneLineEachAndReturnsTheirCount()
    {
        var logger = CreateLogger();
        var catalog = CreateCatalog(SeveralViolations, logger);

        var count = RecordComplianceChecker.TryCheck(catalog, logger);

        Assert.Equal(6, count);
        Assert.Equal(6, logger.Logs.Count);
        Assert.All(logger.Logs, log => Assert.Equal(LogLevel.Error, log.LogLevel));
        Assert.Equal(TwoKeysMessage(), logger.Logs[0].Message);
        Assert.Contains("Missing", logger.Logs[1].Message, StringComparison.Ordinal);
        Assert.Contains("Absent", logger.Logs[2].Message, StringComparison.Ordinal);
        Assert.Contains("a,b", logger.Logs[3].Message, StringComparison.Ordinal);
        Assert.Contains("c,d", logger.Logs[4].Message, StringComparison.Ordinal);
        Assert.Equal(SingleColumnRecordArrayMessage(), logger.Logs[5].Message);
    }

    [Fact]
    public void Check_SeveralViolations_ThrowsTheFirstAndLogsOnlyThat()
    {
        var logger = CreateLogger();
        var catalog = CreateCatalog(SeveralViolations, logger);

        var exception = Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(catalog, logger));

        Assert.Equal(TwoKeysMessage(), exception.Message);
        var log = Assert.Single(logger.Logs);
        Assert.Equal(TwoKeysMessage(), log.Message);
    }

    [Fact]
    public void TryCheck_ValidDeclaration_ReturnsZero()
    {
        var logger = CreateLogger();

        // language=C#
        const string code =
            """
            using Sdp.Attributes;

            [StaticDataRecord("Valid", "Students")]
            public sealed partial record StudentRecord([Key] int Id, string Name);
            """;
        var catalog = CreateCatalog(code, logger);

        var count = RecordComplianceChecker.TryCheck(catalog, logger);

        Assert.Equal(0, count);
        Assert.Empty(logger.Logs);
    }

    private static string TwoKeysMessage()
    {
        return string.Format(CultureInfo.CurrentCulture, Messages.Composite.StaticDataRecordMustHaveAtMostOneKey, "StudentRecord");
    }

    // 타입 검사기가 NotSupportedException 으로 알리는 위반이다.
    private static string SingleColumnRecordArrayMessage()
    {
        return string.Format(CultureInfo.CurrentCulture, Messages.Composite.SingleColumnArrayOnlyPrimitive, "Subjects", "TeacherRecord");
    }

    private static RecordSchemaCatalog CreateCatalog(string code, ILogger logger)
    {
        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);

        return new RecordSchemaCatalog(recordSchemaSet);
    }

    private TestOutputLogger<RecordComplianceCheckerTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RecordComplianceCheckerTests>() is not TestOutputLogger<RecordComplianceCheckerTests> logger)
        {
            throw new InvalidOperationException("로거를 만들지 못했습니다.");
        }

        return logger;
    }
}

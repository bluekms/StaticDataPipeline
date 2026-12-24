using System.Globalization;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Collectors;
using SchemaInfoScanner.Exceptions;
using UnitTest.Utility;
using Xunit.Abstractions;
using ScannerMessages = SchemaInfoScanner.Resources.Messages;

namespace UnitTest.AttributeValidatorTests;

public partial class IgnoreAttributeRuleTests(ITestOutputHelper testOutputHelper)
{
    // ImmutableArray<int>은 [Length] 없이 사용하면 InvalidAttributeUsageException 발생
    // [Ignore]가 붙은 파라미터는 컴플라이언스 검사를 건너뜀
    [Fact]
    public void ParameterLevel_IgnoredParameter_SkipsComplianceCheck()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<IgnoreAttributeRuleTests>() is not TestOutputLogger<IgnoreAttributeRuleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Ignore]
                       ImmutableArray<int> IgnoredParameter,
                       int Id,
                   );
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        RecordComplianceChecker.Check(recordSchemaCatalog, logger);
        Assert.Empty(logger.Logs);
    }

    // [Ignore]가 붙은 레코드는 카탈로그에서 제외됨
    [Fact]
    public void RecordLevel_IgnoredRecord_ExcludedFromCatalog()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<IgnoreAttributeRuleTests>() is not TestOutputLogger<IgnoreAttributeRuleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   [Ignore]
                   public sealed partial record MyRecord(
                       int Id,
                   );
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        Assert.Empty(recordSchemaCatalog.StaticDataRecordSchemata);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void ParameterLevel_KeyOnIgnoredParameter_WarnsOnce()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<IgnoreAttributeRuleTests>() is not TestOutputLogger<IgnoreAttributeRuleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Key] [Ignore] int Id,
                       string Name,
                   );
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        RecordComplianceChecker.Check(recordSchemaCatalog, logger);
        var log = Assert.Single(logger.Logs);
        Assert.Equal(LogLevel.Warning, log.LogLevel);
        var expected = string.Format(CultureInfo.CurrentCulture, ScannerMessages.Composite.KeyOnIgnoredParameter, "Id", "MyRecord");
        Assert.Equal(expected, log.Message);
    }

    [Theory]
    [InlineData("[Key] int Id, string Name")]
    [InlineData("[Ignore] int Id, string Name")]
    [InlineData("[Key] int Id, [Ignore] string Name")]
    public void ParameterLevel_KeyAndIgnoreOnDifferentParameters_DoesNotWarn(string parameters)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<IgnoreAttributeRuleTests>() is not TestOutputLogger<IgnoreAttributeRuleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = $"""
                    [StaticDataRecord("Test", "TestSheet")]
                    public sealed partial record MyRecord({parameters});
                    """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        RecordComplianceChecker.Check(recordSchemaCatalog, logger);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void RecordLevel_KeyOnIgnoredParameterOfIgnoredRecord_DoesNotWarn()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<IgnoreAttributeRuleTests>() is not TestOutputLogger<IgnoreAttributeRuleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   [Ignore]
                   public sealed partial record MyRecord(
                       [Key] [Ignore] int Id,
                       string Name,
                   );
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        Assert.Empty(recordSchemaCatalog.StaticDataRecordSchemata);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void ParameterLevel_KeyOnIgnoredParameterOfMapValue_ReportsOnlyTheError()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<IgnoreAttributeRuleTests>() is not TestOutputLogger<IgnoreAttributeRuleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public sealed partial record ValueRecord(
                       [Key] [Ignore] int Id,
                       string Name,
                   );

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Length(2)] FrozenDictionary<int, ValueRecord> Parameters,
                   );
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));
        var log = Assert.Single(logger.Logs);
        Assert.Equal(LogLevel.Error, log.LogLevel);
    }
}

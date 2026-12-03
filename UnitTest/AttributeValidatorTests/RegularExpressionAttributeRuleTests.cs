using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Collectors;
using SchemaInfoScanner.Exceptions;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.AttributeValidatorTests;

public partial class RegularExpressionAttributeRuleTests(ITestOutputHelper testOutputHelper)
{
    [Fact]
    public void CanUseTest()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RegularExpressionAttributeRuleTests>() is not TestOutputLogger<RegularExpressionAttributeRuleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [RegularExpression(@"^[\w\.-]+@[\w\.-]+\.\w+$")]
                       string EmailAddress,
                   );
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        RecordComplianceChecker.Check(recordSchemaCatalog, logger);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void DisallowTest()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RegularExpressionAttributeRuleTests>() is not TestOutputLogger<RegularExpressionAttributeRuleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [RegularExpression(@"^[\w\.-]+@[\w\.-]+\.\w+$")]
                       int Parameter,
                   );
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));
        Assert.Single(logger.Logs);
    }

    [Theory]
    [InlineData("ImmutableArray<string>")]
    [InlineData("[NullString(\"~\")] ImmutableArray<string?>")]
    [InlineData("FrozenSet<string>")]
    [InlineData("[NullString(\"~\")] FrozenSet<string?>")]
    [InlineData("[SingleColumnCollection(\",\")] ImmutableArray<string>")]
    [InlineData("[SingleColumnCollection(\",\")] [NullString(\"~\")] ImmutableArray<string?>")]
    [InlineData("[SingleColumnCollection(\",\")] FrozenSet<string>")]
    [InlineData("[SingleColumnCollection(\",\")] [NullString(\"~\")] FrozenSet<string?>")]
    public void StringElementCollection_IsAllowed(string parameterType)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        var logger = factory.CreateLogger<RegularExpressionAttributeRuleTests>() as TestOutputLogger<RegularExpressionAttributeRuleTests>;
        if (logger is null)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = $"""
                    [StaticDataRecord("Test", "TestSheet")]
                    public sealed partial record MyRecord(
                        [RegularExpression("^[a-z]+$")] {parameterType} Parameter,
                    );
                    """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        RecordComplianceChecker.Check(recordSchemaCatalog, logger);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("ImmutableArray<int>")]
    [InlineData("FrozenSet<int>")]
    [InlineData("[SingleColumnCollection(\",\")] ImmutableArray<int>")]
    [InlineData("[SingleColumnCollection(\",\")] FrozenSet<Category>")]
    public void NonStringElementCollection_IsRejected(string parameterType)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        var logger = factory.CreateLogger<RegularExpressionAttributeRuleTests>() as TestOutputLogger<RegularExpressionAttributeRuleTests>;
        if (logger is null)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = $$"""
                     public enum Category
                     {
                         Weapon,
                         Armor,
                     }

                     [StaticDataRecord("Test", "TestSheet")]
                     public sealed partial record MyRecord(
                         [RegularExpression("^[a-z]+$")] {{parameterType}} Parameter,
                     );
                     """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));
        Assert.Single(logger.Logs);
    }
}

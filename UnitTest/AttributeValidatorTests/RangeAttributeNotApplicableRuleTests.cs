using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Collectors;
using SchemaInfoScanner.Exceptions;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.AttributeValidatorTests;

public partial class RangeAttributeNotApplicableRuleTests(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("byte", "0", "100")]
    [InlineData("int", "0", "100")]
    [InlineData("long", "0", "100")]
    [InlineData("double", "0", "100")]
    [InlineData("decimal", "0", "100")]
    [InlineData("char", "\"a\"", "\"z\"")]
    [InlineData("string", "\"a\"", "\"z\"")]
    public void AllowedOnSupportedTypes(string type, string min, string max)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeNotApplicableRuleTests>() is not TestOutputLogger<RangeAttributeNotApplicableRuleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = $$"""
                     [StaticDataRecord("Test", "TestSheet")]
                     public sealed partial record MyRecord(
                         [Range({{min}}, {{max}})]
                         {{type}} Parameter,
                     );
                     """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        RecordComplianceChecker.Check(recordSchemaCatalog, logger);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[Length(3)]", "ImmutableArray<int>")]
    [InlineData("[Length(3)]", "FrozenSet<int>")]
    [InlineData("[SingleColumnCollection(\",\")]", "ImmutableArray<int>")]
    [InlineData("[SingleColumnCollection(\",\")]", "FrozenSet<int>")]
    [InlineData("[Length(3)][NullString(\"-\")]", "ImmutableArray<int?>")]
    [InlineData("[Length(3)][NullString(\"-\")]", "FrozenSet<int?>")]
    [InlineData("[SingleColumnCollection(\",\")][NullString(\"-\")]", "ImmutableArray<int?>")]
    [InlineData("[SingleColumnCollection(\",\")][NullString(\"-\")]", "FrozenSet<int?>")]
    public void AllowedOnCollectionOfSupportedElements(string attributes, string type)
    {
        var logger = CreateLogger();

        // language=C#
        var code = $$"""
                     [StaticDataRecord("Test", "TestSheet")]
                     public sealed partial record MyRecord(
                         {{attributes}}[Range(1, 100)] {{type}} Parameter,
                     );
                     """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        RecordComplianceChecker.Check(recordSchemaCatalog, logger);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void RejectedOnCollectionOfBool()
    {
        var logger = CreateLogger();

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Length(3)][Range(0, 1)] ImmutableArray<bool> Parameter,
                   );
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));
        Assert.Single(logger.Logs);
    }

    [Theory]
    [InlineData("", "char")]
    [InlineData("", "string")]
    [InlineData("[NullString(\"\")]", "string?")]
    [InlineData("", "System.DayOfWeek")]
    [InlineData("[DateTimeFormat(\"yyyy-MM-dd\")]", "DateTime")]
    [InlineData("[TimeSpanFormat(\"c\")]", "TimeSpan")]
    [InlineData("[Length(3)]", "ImmutableArray<string>")]
    [InlineData("[Length(3)][NullString(\"-\")]", "ImmutableArray<char?>")]
    [InlineData("[SingleColumnCollection(\",\")]", "FrozenSet<char>")]
    public void NumericFormRejectedOnNonNumericType(string attributes, string type)
    {
        var logger = CreateLogger();

        // language=C#
        var code = $$"""
                     [StaticDataRecord("Test", "TestSheet")]
                     public sealed partial record MyRecord(
                         {{attributes}}[Range(1, 100)] {{type}} Parameter,
                     );
                     """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));
        var log = Assert.Single(logger.Logs);
        Assert.Contains("[Range(\"min\", \"max\")]", log.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("[SingleColumnCollection(\",\")]", "ImmutableArray<int>", "1,5,10")]
    [InlineData("[SingleColumnCollection(\",\")]", "FrozenSet<int>", "1,5,10")]
    [InlineData("[SingleColumnCollection(\",\")][NullString(\"-\")]", "ImmutableArray<int?>", "1,-,10")]
    [InlineData("[Length(3)]", "ImmutableArray<int>", "1|5|10")]
    [InlineData("[Length(3)]", "FrozenSet<int>", "1|5|10")]
    [InlineData("[Length(3)][NullString(\"-\")]", "ImmutableArray<int?>", "1|-|10")]
    public void CollectionElementsInRange_PassExtractionCheck(string attributes, string type, string cellValues)
    {
        var logger = CreateLogger();
        var parameterSchema = CreateCollectionParameterSchema(attributes, type, logger);
        var context = CreateContext(parameterSchema, cellValues);

        parameterSchema.Schema.CheckCompatibility(context);

        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[SingleColumnCollection(\",\")]", "ImmutableArray<int>", "1,5,11")]
    [InlineData("[SingleColumnCollection(\",\")]", "FrozenSet<int>", "0,5,10")]
    [InlineData("[SingleColumnCollection(\",\")][NullString(\"-\")]", "ImmutableArray<int?>", "1,-,11")]
    [InlineData("[Length(3)]", "ImmutableArray<int>", "1|5|11")]
    [InlineData("[Length(3)]", "FrozenSet<int>", "0|5|10")]
    [InlineData("[Length(3)][NullString(\"-\")]", "ImmutableArray<int?>", "1|-|11")]
    public void CollectionElementOutOfRange_FailsExtractionCheck(string attributes, string type, string cellValues)
    {
        var logger = CreateLogger();
        var parameterSchema = CreateCollectionParameterSchema(attributes, type, logger);
        var context = CreateContext(parameterSchema, cellValues);

        Assert.Throws<ArgumentOutOfRangeException>(() => parameterSchema.Schema.CheckCompatibility(context));
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void RejectedOnBool()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeNotApplicableRuleTests>() is not TestOutputLogger<RangeAttributeNotApplicableRuleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Range(0, 1)] bool Parameter,
                   );
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));
        Assert.Single(logger.Logs);
    }

    [Fact]
    public void RejectedOnNullableBool()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeNotApplicableRuleTests>() is not TestOutputLogger<RangeAttributeNotApplicableRuleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [NullString("NULL")]
                       [Range(0, 1)] bool? Parameter,
                   );
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));
        Assert.Single(logger.Logs);
    }

    [Fact]
    public void RejectedOnGuid()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeNotApplicableRuleTests>() is not TestOutputLogger<RangeAttributeNotApplicableRuleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Range("00000000-0000-0000-0000-000000000000", "ffffffff-ffff-ffff-ffff-ffffffffffff")]
                       Guid Parameter,
                   );
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));
        Assert.Single(logger.Logs);
    }

    [Theory]
    [InlineData("[Range(typeof(char), \"A\", \"E\")] char")]
    [InlineData("[Range(typeof(int), \"1\", \"9\")] int")]
    [InlineData("[Range(1)] int")]
    public void RejectedWhenArgumentCountIsNotTwo(string parameter)
    {
        using var korean = new KoreanUiCulture();
        var logger = CreateLogger();

        // language=C#
        var code = $$"""
                     [StaticDataRecord("Test", "TestSheet")]
                     public sealed partial record MyRecord(
                         {{parameter}} Parameter,
                     );
                     """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));
        var log = Assert.Single(logger.Logs);
        Assert.Contains("[Range] 의 인자는 2개여야 합니다", log.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("[Range(null, \"E\")] char")]
    [InlineData("[Range(\"A\", null)] char")]
    [InlineData("[Range(null, null)] char")]
    [InlineData("[Range(default, \"E\")] char")]
    [InlineData("[Range(\"A\", null!)] char")]
    [InlineData("[Range((string?)null, \"E\")] char")]
    [InlineData("[Range(Bounds.None, \"E\")] char")]
    [InlineData("[Range(null, \"9\")] int")]
    [InlineData("[Range(\"a\", null)] string")]
    [InlineData("[NullString(\"-\")][Range(null, \"E\")] char?")]
    [InlineData("[Length(3)][Range(null, \"E\")] ImmutableArray<char>")]
    [InlineData("[SingleColumnCollection(\",\")][Range(\"a\", null)] FrozenSet<string>")]
    [InlineData("[Length(3)][NullString(\"-\")][Range(null, \"E\")] ImmutableArray<char?>")]
    public void RejectedWhenBoundIsNull(string parameter)
    {
        AssertNullBoundRejected(string.Empty, parameter);
        AssertNullBoundRejected("using Sdp.Attributes;", parameter);
    }

    // using 이 없으면 스캐너가 [Range] 의 타입을 찾지 못한 채 인자를 읽고, 있으면 타입을 찾아서 읽는다.
    private void AssertNullBoundRejected(string usings, string parameter)
    {
        using var korean = new KoreanUiCulture();
        var logger = CreateLogger();

        // language=C#
        var code = $$"""
                     {{usings}}

                     public static class Bounds
                     {
                         public const string? None = null;
                     }

                     [StaticDataRecord("Test", "TestSheet")]
                     public sealed partial record MyRecord(
                         {{parameter}} Parameter,
                     );
                     """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));
        var log = Assert.Single(logger.Logs);
        Assert.Contains("[Range] 의 경계에는 null 을 적을 수 없습니다", log.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectedWhenBoundIsNullInNestedRecord()
    {
        using var korean = new KoreanUiCulture();
        var logger = CreateLogger();

        // language=C#
        var code = """
                   public sealed record Grade(
                       [Range(null, "E")] char Rank,
                   );

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       int Id,
                       Grade Grade,
                   );
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);

        Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));
        var log = Assert.Single(logger.Logs);
        Assert.Contains("[Range] 의 경계에는 null 을 적을 수 없습니다", log.Message, StringComparison.Ordinal);
    }

    private TestOutputLogger<RangeAttributeNotApplicableRuleTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        var created = factory.CreateLogger<RangeAttributeNotApplicableRuleTests>();
        if (created is not TestOutputLogger<RangeAttributeNotApplicableRuleTests> logger)
        {
            throw new InvalidOperationException("로거를 만들지 못했다.");
        }

        return logger;
    }

    private static CollectionParameter CreateCollectionParameterSchema(string attributes, string type, ILogger logger)
    {
        // language=C#
        var code = $$"""
                     [StaticDataRecord("Test", "TestSheet")]
                     public sealed partial record MyRecord(
                         {{attributes}}[Range(1, 10)] {{type}} Parameter,
                     );
                     """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);
        RecordComplianceChecker.Check(recordSchemaCatalog, logger);

        var recordSchema = Assert.Single(recordSchemaCatalog.StaticDataRecordSchemata);
        var schema = Assert.Single(recordSchema.ParameterSchemata);

        return new CollectionParameter(schema, new MetadataCatalogs(recordSchemaCatalog));
    }

    // 여러 셀을 쓰는 컬렉션은 값을 | 로 나눠 적는다. 한 셀 컬렉션은 그 셀의 값을 그대로 적는다.
    private static CompatibilityContext CreateContext(CollectionParameter parameter, string cellValues)
    {
        var cells = cellValues
            .Split('|')
            .Select(value => new CellData("A1", value))
            .ToArray();

        return CompatibilityContext.CreateNoCollect(parameter.Catalogs, cells);
    }

    private sealed record CollectionParameter(ParameterSchemaBase Schema, MetadataCatalogs Catalogs);
}

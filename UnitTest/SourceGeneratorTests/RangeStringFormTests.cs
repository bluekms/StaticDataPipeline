using System.Globalization;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using Sdp.Attributes;
using UnitTest.ParameterSchemaCompatibilityTests.PrimitiveTypes;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.SourceGeneratorTests;

public class RangeStringFormTests(ITestOutputHelper testOutputHelper)
{
    [Fact]
    public void Constructor_is_chosen_by_argument_type()
    {
        var logger = CreateLogger();

        var fromInt = new RangeAttribute(0, 100);
        var fromDouble = new RangeAttribute(0.5, 1.5);
        var fromString = new RangeAttribute("0", "100");

        Assert.Equal(0, fromInt.Minimum);
        Assert.Equal(1.5, fromDouble.Maximum);
        Assert.Equal("100", fromString.Maximum);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("", "char", "A", "E")]
    [InlineData("", "long", "1", "9223372036854775807")]
    [InlineData("", "ulong", "0", "18446744073709551615")]
    [InlineData("", "decimal", "0.001", "100")]
    [InlineData("", "string", "apple", "zebra")]
    [InlineData("", "DayOfWeek", "Monday", "Friday")]
    [InlineData("[DateTimeFormat(\"yyyy-MM-dd\")]", "DateOnly", "2020-01-01", "2020-12-31")]
    [InlineData("[TimeSpanFormat(\"c\")]", "TimeSpan", "00:00:00", "01:00:00")]
    [InlineData("[NullString(\"-\")]", "char?", "A", "E")]
    [InlineData("[Length(2)]", "ImmutableArray<char>", "A", "E")]
    public void Mapper_is_generated_for_string_form(string attributes, string type, string minimum, string maximum)
    {
        var logger = CreateLogger();

        var stringForm = SourceGeneratorTestHelper.RunWithFinal(Source(attributes, StringForm(minimum, maximum), type));

        Assert.Empty(stringForm.Run.Diagnostics);

        var stringFormMapper = SourceGeneratorTestHelper.GetSingleTree(stringForm.Run, "CsvMapper.g.cs").ToString();
        Assert.Contains("__ValidateRange_Value", stringFormMapper, StringComparison.Ordinal);

        Assert.Empty(SourceGeneratorTestHelper.GetCompilationWarningsAndErrors(stringForm.Final));
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Typeof_form_is_a_compile_error()
    {
        var logger = CreateLogger();

        var typeofForm = SourceGeneratorTestHelper.RunWithFinal(Source(string.Empty, "[Range(typeof(char), \"A\", \"E\")]", "char"));

        Assert.Empty(typeofForm.Run.Diagnostics);
        var error = Assert.Single(SourceGeneratorTestHelper.GetCompilationWarningsAndErrors(typeofForm.Final));
        Assert.Equal("CS1729", error.Id);
        Assert.Equal("'RangeAttribute' does not contain a constructor that takes 3 arguments", error.GetMessage(CultureInfo.InvariantCulture));
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("SDP0011", "int", "1", "9")]
    [InlineData("SDP0010", "char", "AB", "E")]
    [InlineData("SDP0010", "long", "0", "99999999999999999999")]
    [InlineData("SDP0015", "char", "E", "A")]
    [InlineData("SDP0004", "Guid", "a", "b")]
    public void Diagnostics_are_reported_for_string_form(string diagnosticId, string type, string minimum, string maximum)
    {
        var logger = CreateLogger();

        var stringForm = SourceGeneratorTestHelper.Run(Source(string.Empty, StringForm(minimum, maximum), type));

        Assert.Contains(stringForm.Diagnostics, d => d.Id == diagnosticId);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("", "char", "A", "E", "C", "F")]
    [InlineData("", "long", "1", "10", "5", "11")]
    [InlineData("", "decimal", "0.001", "100", "50", "100.5")]
    [InlineData("", "string", "apple", "zebra", "mango", "zoo")]
    [InlineData("", "System.DayOfWeek", "Monday", "Friday", "Tuesday", "Saturday")]
    [InlineData("[DateTimeFormat(\"yyyy-MM-dd\")]", "DateOnly", "2020-01-01", "2020-12-31", "2020-06-15", "2021-01-01")]
    [InlineData("[TimeSpanFormat(\"c\")]", "TimeSpan", "00:00:00", "01:00:00", "00:30:00", "02:00:00")]
    public void Extraction_checks_string_form(
        string attributes,
        string type,
        string minimum,
        string maximum,
        string valueInRange,
        string valueOutOfRange)
    {
        var logger = CreateLogger();

        var stringForm = CreateScan(ScanCode(attributes, StringForm(minimum, maximum), type), logger);

        stringForm.Check(valueInRange);

        Assert.Throws<ArgumentOutOfRangeException>(() => stringForm.Check(valueOutOfRange));
        Assert.Empty(logger.Logs);
    }

    private static string StringForm(string minimum, string maximum)
    {
        return "[Range(\"" + minimum + "\", \"" + maximum + "\")]";
    }

    private static string Source(string attributes, string range, string type)
    {
        // language=C#
        return $$"""
            using System;
            using System.Collections.Immutable;
            using Sdp.Attributes;
            namespace Test;

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(
                int Id,
                {{attributes}}{{range}} {{type}} Value);
            """;
    }

    private static string ScanCode(string attributes, string range, string type)
    {
        // language=C#
        return $$"""
            [StaticDataRecord("Test", "TestSheet")]
            public sealed partial record MyRecord(
                {{attributes}}{{range}} {{type}} Parameter,
            );
            """;
    }

    private static Scan CreateScan(string code, ILogger logger)
    {
        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var recordSchema = Assert.Single(catalogs.RecordSchemaCatalog.StaticDataRecordSchemata);
        var parameterSchema = Assert.Single(recordSchema.ParameterSchemata);

        return new Scan(parameterSchema, catalogs);
    }

    private TestOutputLogger<RangeStringFormTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        var created = factory.CreateLogger<RangeStringFormTests>();
        if (created is not TestOutputLogger<RangeStringFormTests> logger)
        {
            throw new InvalidOperationException("로거를 만들지 못했다.");
        }

        return logger;
    }

    private sealed record Scan(ParameterSchemaBase Schema, MetadataCatalogs Catalogs)
    {
        public void Check(string value)
        {
            var cells = new[] { new CellData("A1", value) };
            var context = CompatibilityContext.CreateNoCollect(Catalogs, cells);
            Schema.CheckCompatibility(context);
        }
    }
}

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

// [Range("min", "max")] 와 [Range(typeof(T), "min", "max")] 가 같은 파라미터에서 같은 결과를 내는지 본다.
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
        Assert.Null(fromString.OperandType);
        Assert.Empty(logger.Logs);
    }

    // typeof 인자가 파라미터 타입과 다른 줄(int, Guid)도 결과가 같다. 첫 인자는 읽지 않는다.
    [Theory]
    [InlineData("", "char", "char", "A", "E")]
    [InlineData("", "long", "long", "1", "9223372036854775807")]
    [InlineData("", "ulong", "ulong", "0", "18446744073709551615")]
    [InlineData("", "decimal", "decimal", "0.001", "100")]
    [InlineData("", "string", "string", "apple", "zebra")]
    [InlineData("", "DayOfWeek", "DayOfWeek", "Monday", "Friday")]
    [InlineData("[DateTimeFormat(\"yyyy-MM-dd\")]", "DateOnly", "DateOnly", "2020-01-01", "2020-12-31")]
    [InlineData("[DateTimeFormat(\"yyyy-MM-dd\")]", "int", "DateOnly", "2020-01-01", "2020-12-31")]
    [InlineData("[TimeSpanFormat(\"c\")]", "TimeSpan", "TimeSpan", "00:00:00", "01:00:00")]
    [InlineData("[NullString(\"-\")]", "char", "char?", "A", "E")]
    [InlineData("[Length(2)]", "char", "ImmutableArray<char>", "A", "E")]
    [InlineData("[Length(2)]", "Guid", "ImmutableArray<char>", "A", "E")]
    public void Generated_mapper_is_the_same_for_both_forms(
        string attributes,
        string typeofName,
        string type,
        string minimum,
        string maximum)
    {
        var logger = CreateLogger();

        var stringForm = SourceGeneratorTestHelper.RunWithFinal(Source(attributes, StringForm(minimum, maximum), type));
        var typeofForm = SourceGeneratorTestHelper.RunWithFinal(Source(attributes, TypeofForm(typeofName, minimum, maximum), type));

        Assert.Empty(stringForm.Run.Diagnostics);
        Assert.Empty(typeofForm.Run.Diagnostics);

        var stringFormMapper = SourceGeneratorTestHelper.GetSingleTree(stringForm.Run, "CsvMapper.g.cs").ToString();
        var typeofFormMapper = SourceGeneratorTestHelper.GetSingleTree(typeofForm.Run, "CsvMapper.g.cs").ToString();
        Assert.Contains("__ValidateRange_Value", stringFormMapper, StringComparison.Ordinal);
        Assert.Equal(typeofFormMapper, stringFormMapper);

        Assert.Empty(SourceGeneratorTestHelper.GetCompilationWarningsAndErrors(stringForm.Final));
        var obsolete = Assert.Single(SourceGeneratorTestHelper.GetCompilationWarningsAndErrors(typeofForm.Final));
        Assert.Equal("CS0618", obsolete.Id);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("SDP0011", "int", "1", "9")]
    [InlineData("SDP0010", "char", "AB", "E")]
    [InlineData("SDP0010", "long", "0", "99999999999999999999")]
    [InlineData("SDP0015", "char", "E", "A")]
    [InlineData("SDP0004", "Guid", "a", "b")]
    public void Diagnostics_are_the_same_for_both_forms(string diagnosticId, string type, string minimum, string maximum)
    {
        var logger = CreateLogger();

        var stringForm = SourceGeneratorTestHelper.Run(Source(string.Empty, StringForm(minimum, maximum), type));
        var typeofForm = SourceGeneratorTestHelper.Run(Source(string.Empty, TypeofForm(type, minimum, maximum), type));

        var stringFormMessages = stringForm.Diagnostics
            .Select(d => d.Id + ": " + d.GetMessage(CultureInfo.InvariantCulture))
            .ToList();
        var typeofFormMessages = typeofForm.Diagnostics
            .Select(d => d.Id + ": " + d.GetMessage(CultureInfo.InvariantCulture))
            .ToList();

        Assert.Contains(stringForm.Diagnostics, d => d.Id == diagnosticId);
        Assert.Equal(typeofFormMessages, stringFormMessages);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("", "char", "char", "A", "E", "C", "F")]
    [InlineData("", "long", "long", "1", "10", "5", "11")]
    [InlineData("", "decimal", "decimal", "0.001", "100", "50", "100.5")]
    [InlineData("", "string", "string", "apple", "zebra", "mango", "zoo")]
    [InlineData("", "DayOfWeek", "System.DayOfWeek", "Monday", "Friday", "Tuesday", "Saturday")]
    [InlineData("[DateTimeFormat(\"yyyy-MM-dd\")]", "DateOnly", "DateOnly", "2020-01-01", "2020-12-31", "2020-06-15", "2021-01-01")]
    [InlineData("[DateTimeFormat(\"yyyy-MM-dd\")]", "int", "DateOnly", "2020-01-01", "2020-12-31", "2020-06-15", "2021-01-01")]
    [InlineData("[TimeSpanFormat(\"c\")]", "TimeSpan", "TimeSpan", "00:00:00", "01:00:00", "00:30:00", "02:00:00")]
    public void Extraction_check_is_the_same_for_both_forms(
        string attributes,
        string typeofName,
        string type,
        string minimum,
        string maximum,
        string valueInRange,
        string valueOutOfRange)
    {
        var logger = CreateLogger();

        var stringForm = CreateScan(ScanCode(attributes, StringForm(minimum, maximum), type), logger);
        var typeofForm = CreateScan(ScanCode(attributes, TypeofForm(typeofName, minimum, maximum), type), logger);

        stringForm.Check(valueInRange);
        typeofForm.Check(valueInRange);

        var stringFormError = Assert.Throws<ArgumentOutOfRangeException>(() => stringForm.Check(valueOutOfRange));
        var typeofFormError = Assert.Throws<ArgumentOutOfRangeException>(() => typeofForm.Check(valueOutOfRange));
        Assert.Equal(typeofFormError.Message, stringFormError.Message);
        Assert.Empty(logger.Logs);
    }

    private static string StringForm(string minimum, string maximum)
    {
        return "[Range(\"" + minimum + "\", \"" + maximum + "\")]";
    }

    private static string TypeofForm(string typeofName, string minimum, string maximum)
    {
        return "[Range(typeof(" + typeofName + "), \"" + minimum + "\", \"" + maximum + "\")]";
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

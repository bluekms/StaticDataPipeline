using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Collectors;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using UnitTest.Utility;
using Xunit.Abstractions;
using ScannerMessages = SchemaInfoScanner.Resources.Messages;

namespace UnitTest.ParameterSchemaCompatibilityTests.PrimitiveTypes;

public partial class EnumForeignKeyTests(ITestOutputHelper testOutputHelper)
{
    private const string ForeignKey = "[ForeignKey(\"Foo\", \"Id\")] ";
    private const string SwitchForeignKey = "[SwitchForeignKey(\"Kind\", \"1\", \"Foo\", \"Id\")] ";
    private const string KeyRecord = "[Key] FooKey Id, string Name";
    private const string NonKeyRecord = "[Key] int Id, FooKey Kind";
    private const string WrappedKeyRecord = "[Key] FooId Id, string Name";

    [Theory]
    [InlineData(ForeignKey + "FooKey Foo", "5000000000")]
    [InlineData(ForeignKey + "FooKey Foo", "Basic")]
    [InlineData(ForeignKey + "FooKey Foo", "+7")]
    [InlineData("[NullString(\"\")] " + ForeignKey + "FooKey? Foo", "7")]
    [InlineData("[NullString(\"\")] " + ForeignKey + "FooKey? Foo", "")]
    [InlineData("[Length(2)] " + ForeignKey + "ImmutableArray<FooKey> Foos", "7|Basic")]
    [InlineData("[SingleColumnCollection(\",\")] " + ForeignKey + "FrozenSet<FooKey> Foos", "7,8")]
    [InlineData("int Kind, " + SwitchForeignKey + "FooKey Foo", "1|7")]
    public void ForeignKeyOfKeyEnum_MemberNameOrUnderlyingInteger_Passes(string parameters, string cellValues)
    {
        var logger = CreateLogger();

        var exception = Record.Exception(() => Check(KeyRecord, parameters, cellValues, logger));

        Assert.Null(exception);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData(ForeignKey + "FooKey Foo", "abc", "abc", "A1", "Foo")]
    [InlineData(ForeignKey + "FooKey Foo", "1.5", "1.5", "A1", "Foo")]
    [InlineData(ForeignKey + "FooKey Foo", "99999999999999999999", "99999999999999999999", "A1", "Foo")]
    [InlineData(ForeignKey + "FooKey Foo", " 7", " 7", "A1", "Foo")]
    [InlineData(ForeignKey + "FooKey Foo", "7 ", "7 ", "A1", "Foo")]
    [InlineData(ForeignKey + "FooKey Foo", " Basic", " Basic", "A1", "Foo")]
    [InlineData("[Length(2)] " + ForeignKey + "ImmutableArray<FooKey> Foos", "7|abc", "abc", "A2", "Foos")]
    public void ForeignKeyOfKeyEnum_ValueThatIsNotAnUnderlyingInteger_Throws(
        string parameters,
        string cellValues,
        string rejectedValue,
        string rejectedAddress,
        string rejectedColumn)
    {
        var logger = CreateLogger();

        var exception = Assert.Throws<InvalidOperationException>(() => Check(KeyRecord, parameters, cellValues, logger));

        var format = ScannerMessages.Composite.InvalidCellValueForKeyEnum;
        Assert.Equal(ExpectedMessage(format, rejectedValue, rejectedAddress, rejectedColumn), exception.Message);
        Assert.Empty(logger.Logs);
    }

    // 키로 쓰지 않는 enum 은 외래 키 컬럼이어도 숫자를 받지 않는다. 멤버의 값과 같은 숫자(1)도 받지 않는다.
    [Theory]
    [InlineData(NonKeyRecord, ForeignKey + "FooKey Foo", "7")]
    [InlineData(NonKeyRecord, ForeignKey + "FooKey Foo", "1")]
    [InlineData(NonKeyRecord, "int Kind, " + SwitchForeignKey + "FooKey Foo", "1|7")]
    [InlineData(KeyRecord, "FooKey Foo", "7")]
    public void EnumThatDoesNotReadNumbers_UnderlyingInteger_Throws(string targetRecord, string parameters, string cellValues)
    {
        var logger = CreateLogger();

        var exception = Assert.Throws<InvalidOperationException>(() => Check(targetRecord, parameters, cellValues, logger));

        var address = cellValues.Contains('|', StringComparison.Ordinal) ? "A2" : "A1";
        var value = cellValues.Split('|')[^1];
        Assert.Equal(ExpectedMessage(ScannerMessages.Composite.InvalidCellValueForEnum, value, address, "Foo"), exception.Message);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData(KeyRecord, "[Key] FooId Id", "5000000000")]
    [InlineData(KeyRecord, "[Key] FooId Id", "Basic")]
    [InlineData(WrappedKeyRecord, ForeignKey + "FooKey Foo", "7")]
    [InlineData(WrappedKeyRecord, ForeignKey + "FooId Foo", "7")]
    [InlineData(WrappedKeyRecord, "[NullString(\"\")] " + ForeignKey + "FooId? Foo", "7")]
    [InlineData(WrappedKeyRecord, "[Length(2)] " + ForeignKey + "ImmutableArray<FooId> Foos", "7|Basic")]
    [InlineData(WrappedKeyRecord, "[Length(2)] " + ForeignKey + "FrozenSet<FooId> Foos", "7|8")]
    public void WrappedEnumKeyOrItsForeignKey_MemberNameOrUnderlyingInteger_Passes(
        string targetRecord,
        string parameters,
        string cellValues)
    {
        var logger = CreateLogger();

        var exception = Record.Exception(() => Check(targetRecord, parameters, cellValues, logger));

        Assert.Null(exception);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData(WrappedKeyRecord, "FooId Foo", "7", "InvalidCellValueForEnum")]
    [InlineData(NonKeyRecord, ForeignKey + "FooId Foo", "7", "InvalidCellValueForEnum")]
    [InlineData(KeyRecord, "[Key] FooId Id", "abc", "InvalidCellValueForKeyEnum")]
    public void WrappedEnum_ValueTheColumnDoesNotRead_Throws(
        string targetRecord,
        string parameters,
        string cellValue,
        string expectedFormat)
    {
        var logger = CreateLogger();

        var exception = Assert.Throws<InvalidOperationException>(() => Check(targetRecord, parameters, cellValue, logger));

        var format = expectedFormat == "InvalidCellValueForKeyEnum"
            ? ScannerMessages.Composite.InvalidCellValueForKeyEnum
            : ScannerMessages.Composite.InvalidCellValueForEnum;
        Assert.Equal(ExpectedMessage(format, cellValue, "A1", "Value"), exception.Message);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[SingleColumnCollection(\",\")] " + ForeignKey + "FrozenSet<FooKey> Foos", "1,Basic", "A1, A1", "'1', 'Basic'")]
    [InlineData("[SingleColumnCollection(\",\")] " + ForeignKey + "FrozenSet<FooKey> Foos", "7,07", "A1, A1", "'7', '07'")]
    [InlineData("[SingleColumnCollection(\",\")] " + ForeignKey + "FrozenSet<FooKey> Foos", "Basic,Alias", "A1, A1", "'Basic', 'Alias'")]
    [InlineData("[SingleColumnCollection(\",\")] " + ForeignKey + "FrozenSet<FooKey> Foos", "Basic,Basic", "A1, A1", "'Basic'")]
    [InlineData("[Length(2)] " + ForeignKey + "FrozenSet<FooKey> Foos", "Basic|1", "A1, A2", "'Basic', '1'")]
    [InlineData("[Length(2)] " + ForeignKey + "FrozenSet<FooId> Foos", "7|07", "A1, A2", "'7', '07'")]
    public void EnumSet_SameValueWrittenDifferently_ThrowsShowingEveryWrittenText(
        string parameters,
        string cellValues,
        string expectedAddresses,
        string expectedValues)
    {
        var logger = CreateLogger();

        var exception = Assert.Throws<InvalidOperationException>(() => Check(KeyRecord, parameters, cellValues, logger));

        var format = ScannerMessages.Composite.DuplicateValuesInArgument;
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, format, expectedAddresses, expectedValues), exception.Message);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void ForeignKeyOfNonKeyEnum_MemberName_Passes()
    {
        var logger = CreateLogger();

        var exception = Record.Exception(() => Check(NonKeyRecord, ForeignKey + "FooKey Foo", "Basic", logger));

        Assert.Null(exception);
        Assert.Empty(logger.Logs);
    }

    private static void Check(string targetRecord, string parameters, string cellValues, ILogger logger)
    {
        // language=C#
        var code = $$"""
                     public enum FooKey : long { Basic = 1, Alias = 1 }

                     public sealed record FooId(FooKey Value);

                     [StaticDataRecord("Test", "FooSheet")]
                     public sealed partial record FooRecord({{targetRecord}});

                     [StaticDataRecord("Test", "TestSheet")]
                     public sealed partial record MyRecord(
                         {{parameters}}
                     );
                     """;

        var catalogs = CreateCatalogs(code, logger);
        var separator = cellValues.Contains('|', StringComparison.Ordinal) ? '|' : '\0';
        var cells = cellValues
            .Split(separator)
            .Select((value, index) => new CellData(FormattableString.Invariant($"A{index + 1}"), value))
            .ToArray();
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        var recordSchema = Assert.Single(catalogs.RecordSchemaCatalog.StaticDataRecordSchemata, x => x.RecordName.Name == "MyRecord");
        foreach (var parameterSchema in recordSchema.ParameterSchemata)
        {
            parameterSchema.CheckCompatibility(context);
        }
    }

    private static string ExpectedMessage(CompositeFormat format, string value, string address, string columnName)
    {
        return string.Format(CultureInfo.CurrentCulture, format, value, address, "FooKey", columnName, "long");
    }

    private TestOutputLogger<EnumForeignKeyTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<EnumForeignKeyTests>() is not TestOutputLogger<EnumForeignKeyTests> logger)
        {
            throw new InvalidOperationException("로거를 만들지 못했습니다.");
        }

        return logger;
    }

    private static MetadataCatalogs CreateCatalogs(string code, ILogger logger)
    {
        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);
        RecordComplianceChecker.Check(recordSchemaCatalog, logger);

        return new(recordSchemaCatalog);
    }
}

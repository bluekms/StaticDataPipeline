using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Collectors;
using SchemaInfoScanner.Exceptions;
using UnitTest.Utility;
using Xunit.Abstractions;
using ScannerMessages = SchemaInfoScanner.Resources.Messages;

namespace UnitTest.AttributeValidatorTests;

public class NullArgumentAndMapNullabilityTests(ITestOutputHelper testOutputHelper)
{
    [Fact]
    public void NullStringWithNullArgument_IsRejectedWithDedicatedMessage()
    {
        var logger = CreateLogger();

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       int Id,
                       [NullString(null)] int? Bonus
                   );
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(new RecordSchemaSet(loadResult, logger));

        var ex = Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));

        Assert.Contains(Format(ScannerMessages.Composite.AttributeArgumentMustNotBeNull, "NullString", "Bonus", "MyRecord"), ex.Message, StringComparison.Ordinal);
        Assert.Single(logger.Logs);
    }

    [Theory]
    [InlineData("ImmutableArray<int>")]
    [InlineData("FrozenSet<int>")]
    public void SingleColumnCollectionWithNullSeparator_IsRejectedWithDedicatedMessage(string collectionType)
    {
        var logger = CreateLogger();

        // language=C#
        const string template = """
                                [StaticDataRecord("Test", "TestSheet")]
                                public sealed partial record MyRecord(
                                    int Id,
                                    [SingleColumnCollection(null)] __COLLECTION__ Tags
                                );
                                """;
        var code = template.Replace("__COLLECTION__", collectionType, StringComparison.Ordinal);

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);

        var ex = Assert.Throws<NotSupportedException>(() => new RecordSchemaSet(loadResult, logger));

        Assert.Equal(Format(ScannerMessages.Composite.AttributeArgumentMustNotBeNull, "SingleColumnCollection", "Tags", "MyRecord"), ex.Message);
        Assert.Single(logger.Logs);
    }

    [Fact]
    public void SingleColumnCollectionOfBrandingWithNullSeparator_IsRejectedWithDedicatedMessage()
    {
        var logger = CreateLogger();

        // language=C#
        var code = """
                   public readonly record struct ItemId(int Value);

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       int Id,
                       [SingleColumnCollection(null)] ImmutableArray<ItemId> ItemIds
                   );
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(new RecordSchemaSet(loadResult, logger));

        var ex = Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));

        Assert.Contains(Format(ScannerMessages.Composite.AttributeArgumentMustNotBeNull, "SingleColumnCollection", "ItemIds", "MyRecord"), ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("null, \"End\"", "startColumnName")]
    [InlineData("\"Start\", null", "endColumnName")]
    public void IntervalWithNullColumnName_ReportsRecordAndArgument(string arguments, string argumentName)
    {
        var logger = CreateLogger();

        // language=C#
        const string template = """
                                [StaticDataRecord("Test", "TestSheet")]
                                [Interval(__ARGUMENTS__)]
                                public sealed partial record MyRecord(
                                    [Key] int Id,
                                    int Start,
                                    int End
                                );
                                """;
        var code = template.Replace("__ARGUMENTS__", arguments, StringComparison.Ordinal);

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(new RecordSchemaSet(loadResult, logger));

        var ex = Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));

        Assert.Equal(Format(ScannerMessages.Composite.IntervalColumnNameIsNull, "MyRecord", argumentName), ex.Message);
    }

    [Fact]
    public void SingleColumnCollectionOnDictionary_ReportsRecordAndParameter()
    {
        var logger = CreateLogger();

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [SingleColumnCollection(",")] FrozenDictionary<int, Reward> Rewards
                   );

                   public sealed record Reward([Key] int Grade, int Amount);
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(new RecordSchemaSet(loadResult, logger));

        var ex = Assert.Throws<InvalidAttributeUsageException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));

        Assert.Contains(Format(ScannerMessages.Composite.SingleColumnCollectionNotForMap, "Rewards", "MyRecord"), ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DictionaryWithIgnoredValueRecord_ReportsRecordAndParameter()
    {
        var logger = CreateLogger();

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Length(1)] FrozenDictionary<int, Reward> Rewards
                   );

                   [Ignore]
                   public sealed record Reward([Key] int Grade, int Amount);
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(new RecordSchemaSet(loadResult, logger));

        var ex = Assert.Throws<NotSupportedException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));

        Assert.Equal(Format(ScannerMessages.Composite.NotSupportedParameterType, "Rewards", "Reward", "MyRecord"), ex.Message);
    }

    [Theory]
    [InlineData("FrozenSet<FrozenSet<int>>", "FrozenSet<int>")]
    [InlineData("ImmutableArray<ImmutableArray<int>>", "ImmutableArray<int>")]
    public void CollectionOfCollections_ReportsElementType(string collectionType, string elementType)
    {
        var logger = CreateLogger();

        // language=C#
        var code = $$"""
                     [StaticDataRecord("Test", "TestSheet")]
                     public sealed partial record MyRecord(
                         int Id,
                         [Length(2)] {{collectionType}} Groups
                     );
                     """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);

        var ex = Assert.Throws<NotSupportedException>(() => new RecordSchemaSet(loadResult, logger));

        Assert.Equal(Format(ScannerMessages.Composite.NotSupportedNestedCollectionType, "Groups", elementType, "MyRecord"), ex.Message);
    }

    [Theory]
    [InlineData("ImmutableArray<object>")]
    [InlineData("FrozenSet<object>")]
    public void CollectionOfNonRecordType_ReportsElementType(string collectionType)
    {
        var logger = CreateLogger();

        // language=C#
        var code = $$"""
                     [StaticDataRecord("Test", "TestSheet")]
                     public sealed partial record MyRecord(
                         int Id,
                         [Length(2)] {{collectionType}} Items
                     );
                     """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);

        var ex = Assert.Throws<NotSupportedException>(() => new RecordSchemaSet(loadResult, logger));

        Assert.Equal(Format(ScannerMessages.Composite.FactoryNotSupportedRecordType, "Items", "object", "MyRecord"), ex.Message);
    }

    [Theory]
    [InlineData("Reward Bonus", "Reward")]
    [InlineData("[Length(2)] ImmutableArray<Reward> Bonus", "ImmutableArray<Reward>")]
    [InlineData("[Length(2)] FrozenSet<Reward> Bonus", "FrozenSet<Reward>")]
    public void IgnoredRecordAsParameterType_ReportsRecordAndParameter(string parameter, string parameterType)
    {
        var logger = CreateLogger();

        // language=C#
        var code = $$"""
                     [StaticDataRecord("Test", "TestSheet")]
                     public sealed partial record MyRecord(
                         int Id,
                         {{parameter}}
                     );

                     [Ignore]
                     public sealed record Reward(int Grade, int Amount);
                     """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(new RecordSchemaSet(loadResult, logger));

        var ex = Assert.Throws<NotSupportedException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));

        Assert.Equal(Format(ScannerMessages.Composite.NotSupportedParameterType, "Bonus", parameterType, "MyRecord"), ex.Message);
        var inner = Assert.IsType<KeyNotFoundException>(ex.InnerException);
        Assert.Equal(Format(ScannerMessages.Composite.RecordSchemaNotFound, "Reward"), inner.Message);
    }

    [Fact]
    public void GenericRecordParameter_ReportsRecordParameterAndType()
    {
        var logger = CreateLogger();

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       int Id,
                       Wrapper<int> Holder
                   );

                   public sealed record Wrapper<T>(T Value, int Count);
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);

        var ex = Assert.Throws<NotSupportedException>(() => new RecordSchemaSet(loadResult, logger));

        Assert.Equal(Format(ScannerMessages.Composite.NotSupportedParameterType, "Value", "T", "Wrapper"), ex.Message);
    }

    [Theory]
    [InlineData("Empty Slot", "Slot", "MyRecord")]
    [InlineData("[Length(2)] ImmutableArray<Empty> Slots", "Slots", "MyRecord")]
    [InlineData("[Length(2)] FrozenSet<Empty> Slots", "Slots", "MyRecord")]
    [InlineData("[Length(2)] FrozenDictionary<int, Empty> Slots", "Slots", "MyRecord")]
    [InlineData("Holder Holder", "Inner", "Holder")]
    [InlineData("NoConstructor Slot", "Slot", "MyRecord", "NoConstructor")]
    [InlineData("AllIgnored Slot", "Slot", "MyRecord", "AllIgnored")]
    public void RecordWithoutParametersAsParameterType_ReportsRecordAndParameter(
        string parameter,
        string parameterName,
        string recordName,
        string emptyRecordName = "Empty")
    {
        var logger = CreateLogger();

        // language=C#
        const string template = """
                                [StaticDataRecord("Test", "TestSheet")]
                                public sealed partial record MyRecord(
                                    int Id,
                                    __PARAMETER__
                                );

                                public sealed record Empty();

                                public sealed record NoConstructor;

                                public sealed record AllIgnored([Ignore] int Memo);

                                public sealed record Holder(int Count, Empty Inner);
                                """;
        var code = template.Replace("__PARAMETER__", parameter, StringComparison.Ordinal);

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(new RecordSchemaSet(loadResult, logger));

        var ex = Assert.Throws<NotSupportedException>(() => RecordComplianceChecker.Check(recordSchemaCatalog, logger));

        Assert.Equal(Format(ScannerMessages.Composite.RecordParameterTypeHasNoParameters, parameterName, emptyRecordName, recordName), ex.Message);
    }

    [Fact]
    public void DictionaryWithNullableKey_ReportsParameterName()
    {
        var logger = CreateLogger();

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Length(1)] FrozenDictionary<int?, Reward> Rewards
                   );

                   public sealed record Reward([Key] int Grade, int Amount);
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);

        var ex = Assert.Throws<NotSupportedException>(() => new RecordSchemaSet(loadResult, logger));

        Assert.Equal(Format(ScannerMessages.Composite.DictionaryKeyMustBeNonNullable, "Rewards", "MyRecord"), ex.Message);
        Assert.Single(logger.Logs);
    }

    [Fact]
    public void DictionaryWithNullableValue_ReportsParameterName()
    {
        var logger = CreateLogger();

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Length(1)] FrozenDictionary<int, Reward?> Rewards
                   );

                   public sealed record Reward([Key] int Grade, int Amount);
                   """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);

        var ex = Assert.Throws<NotSupportedException>(() => new RecordSchemaSet(loadResult, logger));

        Assert.Equal(Format(ScannerMessages.Composite.DictionaryValueMustBeNonNullable, "Rewards", "MyRecord"), ex.Message);
        Assert.Single(logger.Logs);
    }

    private static string Format(CompositeFormat format, params object[] args)
    {
        return string.Format(CultureInfo.CurrentCulture, format, args);
    }

    private TestOutputLogger<NullArgumentAndMapNullabilityTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<NullArgumentAndMapNullabilityTests>() is not TestOutputLogger<NullArgumentAndMapNullabilityTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}

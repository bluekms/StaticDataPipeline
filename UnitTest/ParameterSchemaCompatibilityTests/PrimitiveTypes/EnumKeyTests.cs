using System.Globalization;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Collectors;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using UnitTest.Utility;
using Xunit.Abstractions;
using ScannerMessages = SchemaInfoScanner.Resources.Messages;

namespace UnitTest.ParameterSchemaCompatibilityTests.PrimitiveTypes;

public partial class EnumKeyTests(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("1")]
    [InlineData("42")]
    [InlineData("999999")]
    public void KeyEnum_UndefinedIntValue_Passes(string argument)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<EnumKeyTests>() is not TestOutputLogger<EnumKeyTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum ItemId { None = 0 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Key] ItemId Id,
                   );
                   """;

        var catalogs = CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", argument) };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                parameterSchema.CheckCompatibility(context);
            }
        }

        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("42")]
    public void NonKeyEnum_UndefinedIntValue_Throws(string argument)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<EnumKeyTests>() is not TestOutputLogger<EnumKeyTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum ItemCategory { Consumable, Weapon, Armor }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       ItemCategory Category,
                   );
                   """;

        var catalogs = CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", argument) };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                Assert.Throws<InvalidOperationException>(() => parameterSchema.CheckCompatibility(context));
            }
        }

        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("Consumable")]
    [InlineData("Weapon")]
    public void NonKeyEnum_DefinedMember_Passes(string argument)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<EnumKeyTests>() is not TestOutputLogger<EnumKeyTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum ItemCategory { Consumable, Weapon, Armor }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       ItemCategory Category,
                   );
                   """;

        var catalogs = CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", argument) };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                parameterSchema.CheckCompatibility(context);
            }
        }

        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("None")]
    [InlineData("-7")]
    public void KeyEnum_MemberNameOrNegativeInt_Passes(string argument)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<EnumKeyTests>() is not TestOutputLogger<EnumKeyTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum ItemId { None = 0 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Key] ItemId Id,
                   );
                   """;

        var catalogs = CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", argument) };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                parameterSchema.CheckCompatibility(context);
            }
        }

        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("Sword")]
    [InlineData("none")]
    [InlineData("1.5")]
    [InlineData("0x10")]
    [InlineData("99999999999")]
    public void KeyEnum_NeitherMemberNameNorInt_Throws(string argument)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<EnumKeyTests>() is not TestOutputLogger<EnumKeyTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum ItemId { None = 0 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Key] ItemId Id,
                   );
                   """;

        var catalogs = CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", argument) };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        var checkedCount = 0;
        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                var exception = Assert.Throws<InvalidOperationException>(() => parameterSchema.CheckCompatibility(context));
                Assert.Equal(KeyEnumMessage(argument, "A1", parameterSchema), exception.Message);
                checkedCount++;
            }
        }

        Assert.Equal(1, checkedCount);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("sbyte", "-128", false)]
    [InlineData("sbyte", "127", false)]
    [InlineData("sbyte", "128", true)]
    [InlineData("byte", "255", false)]
    [InlineData("byte", "256", true)]
    [InlineData("byte", "-1", true)]
    [InlineData("short", "32767", false)]
    [InlineData("short", "32768", true)]
    [InlineData("ushort", "65535", false)]
    [InlineData("ushort", "65536", true)]
    [InlineData("ushort", "-1", true)]
    [InlineData("int", "2147483647", false)]
    [InlineData("int", "2147483648", true)]
    [InlineData("uint", "4294967295", false)]
    [InlineData("uint", "4294967296", true)]
    [InlineData("uint", "-1", true)]
    [InlineData("long", "9223372036854775807", false)]
    [InlineData("long", "9223372036854775808", true)]
    [InlineData("ulong", "18446744073709551615", false)]
    [InlineData("ulong", "18446744073709551616", true)]
    [InlineData("ulong", "-1", true)]
    public void KeyEnum_UndefinedInt_IsReadAsTheUnderlyingType(string underlyingType, string argument, bool shouldThrow)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<EnumKeyTests>() is not TestOutputLogger<EnumKeyTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = $$"""
                     public enum Slot : {{underlyingType}} { None = 0 }

                     [StaticDataRecord("Test", "TestSheet")]
                     public sealed partial record MyRecord(
                         [Key] Slot Id,
                     );
                     """;

        var catalogs = CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", argument) };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        var checkedCount = 0;
        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                var exception = Record.Exception(() => parameterSchema.CheckCompatibility(context));
                if (shouldThrow)
                {
                    var invalid = Assert.IsType<InvalidOperationException>(exception);
                    Assert.Equal(KeyEnumMessage(argument, "A1", parameterSchema), invalid.Message);
                }
                else
                {
                    Assert.Null(exception);
                }

                checkedCount++;
            }
        }

        Assert.Equal(1, checkedCount);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("Slime")]
    [InlineData("1500")]
    public void KeyEnumWithRange_MemberNameOrIntInsideRange_Passes(string argument)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<EnumKeyTests>() is not TestOutputLogger<EnumKeyTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum MonsterId { Slime = 1001 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Key] [Range("1000", "9999")] MonsterId Id,
                   );
                   """;

        var catalogs = CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", argument) };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                parameterSchema.CheckCompatibility(context);
            }
        }

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void KeyEnumWithRange_UnknownName_ThrowsNamingTheCellBeforeRangeIsChecked()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<EnumKeyTests>() is not TestOutputLogger<EnumKeyTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum MonsterId { Slime = 1001 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Key] [Range("1000", "9999")] MonsterId Id,
                   );
                   """;

        var catalogs = CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", "Dragon") };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        var checkedCount = 0;
        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                var exception = Assert.Throws<InvalidOperationException>(() => parameterSchema.CheckCompatibility(context));
                Assert.Equal(KeyEnumMessage("Dragon", "A1", parameterSchema), exception.Message);
                checkedCount++;
            }
        }

        Assert.Equal(1, checkedCount);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void DictionaryKeyEnum_SameValueWrittenAsNameAndNumber_ThrowsShowingBothTexts()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<EnumKeyTests>() is not TestOutputLogger<EnumKeyTests> logger)
        {
            throw new InvalidOperationException("로거를 만들지 못했습니다.");
        }

        // language=C#
        var code = """
                   public enum SkillId { Heal = 1002 }

                   public sealed record SkillLevel([Key] SkillId Skill, int Level);

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Length(2)] FrozenDictionary<SkillId, SkillLevel> Levels,
                   );
                   """;

        var catalogs = CreateCatalogs(code, logger);
        var cells = new[]
        {
            new CellData("A1", "Heal"),
            new CellData("B1", "1"),
            new CellData("C1", "1002"),
            new CellData("D1", "2"),
        };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);
        var recordSchema = Assert.Single(catalogs.RecordSchemaCatalog.StaticDataRecordSchemata);
        var parameterSchema = Assert.Single(recordSchema.ParameterSchemata);

        var exception = Assert.Throws<InvalidOperationException>(() => parameterSchema.CheckCompatibility(context));

        var format = ScannerMessages.Composite.DuplicateValuesInArgument;
        var expected = string.Format(CultureInfo.CurrentCulture, format, "A1, C1", "'Heal', '1002'");
        Assert.Equal(expected, exception.Message);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("1002")]
    [InlineData("1003")]
    public void EnumInsideNestedKeyRecord_Number_ThrowsAsAnEnumThatReadsNamesOnly(string argument)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<EnumKeyTests>() is not TestOutputLogger<EnumKeyTests> logger)
        {
            throw new InvalidOperationException("로거를 만들지 못했습니다.");
        }

        // language=C#
        var code = """
                   public enum SkillId { Heal = 1002 }

                   public sealed record Slot(int Index, SkillId Skill);

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Key] Slot Id,
                   );
                   """;

        var catalogs = CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", "1"), new CellData("B1", argument) };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);
        var recordSchema = Assert.Single(catalogs.RecordSchemaCatalog.StaticDataRecordSchemata);
        var parameterSchema = Assert.Single(recordSchema.ParameterSchemata);

        var exception = Assert.Throws<InvalidOperationException>(() => parameterSchema.CheckCompatibility(context));

        var format = ScannerMessages.Composite.InvalidCellValueForEnum;
        var expected = string.Format(CultureInfo.CurrentCulture, format, argument, "B1", "SkillId", "Skill");
        Assert.Equal(expected, exception.Message);
        Assert.Empty(logger.Logs);
    }

    private static string KeyEnumMessage(string value, string address, ParameterSchemaBase parameterSchema)
    {
        return string.Format(
            CultureInfo.CurrentCulture,
            ScannerMessages.Composite.InvalidCellValueForKeyEnum,
            value,
            address,
            parameterSchema.NamedTypeSymbol.ToString(),
            parameterSchema.ColumnName,
            parameterSchema.NamedTypeSymbol.EnumUnderlyingType!.ToDisplayString());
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

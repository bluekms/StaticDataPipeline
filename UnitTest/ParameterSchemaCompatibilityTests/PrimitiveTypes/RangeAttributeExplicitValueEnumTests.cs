using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.ParameterSchemaCompatibilityTests.PrimitiveTypes;

public class RangeAttributeExplicitValueEnumTests(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("Slime")]
    [InlineData("BossDragon")]
    public void ExplicitValueEnum_MemberNameInRange_Succeeds(string value)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeExplicitValueEnumTests>() is not TestOutputLogger<RangeAttributeExplicitValueEnumTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum MonsterId { Slime = 1001, BossDragon = 9001 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Range(typeof(MonsterId), "1000", "9999")]
                       MonsterId Parameter,
                   );
                   """;

        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", value) };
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
    public void ExplicitValueEnum_MemberNameOutOfRange_Throws()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeExplicitValueEnumTests>() is not TestOutputLogger<RangeAttributeExplicitValueEnumTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum MonsterId { Slime = 1001, BossDragon = 9001 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Range(typeof(MonsterId), "2000", "9999")]
                       MonsterId Parameter,
                   );
                   """;

        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", "Slime") };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => parameterSchema.CheckCompatibility(context));
            }
        }

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void ExplicitValueEnum_MemberNameBounds_Succeeds()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeExplicitValueEnumTests>() is not TestOutputLogger<RangeAttributeExplicitValueEnumTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum MonsterId { Slime = 1001, BossDragon = 9001 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Range(typeof(MonsterId), "Slime", "BossDragon")]
                       MonsterId Parameter,
                   );
                   """;

        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", "Slime") };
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
    public void MixedEnum_ImplicitMemberFollowsExplicitValue_Succeeds()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeExplicitValueEnumTests>() is not TestOutputLogger<RangeAttributeExplicitValueEnumTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum Tier { Bronze = 10, Silver, Gold = 20 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Range(typeof(Tier), "11", "11")]
                       Tier Parameter,
                   );
                   """;

        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", "Silver") };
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
    public void MixedEnum_ImplicitMemberFollowsExplicitValue_OutOfRangeThrows()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeExplicitValueEnumTests>() is not TestOutputLogger<RangeAttributeExplicitValueEnumTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum Tier { Bronze = 10, Silver, Gold = 20 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Range(typeof(Tier), "12", "12")]
                       Tier Parameter,
                   );
                   """;

        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", "Silver") };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => parameterSchema.CheckCompatibility(context));
            }
        }

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void NegativeLiteralEnum_ResolvesSign_Succeeds()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeExplicitValueEnumTests>() is not TestOutputLogger<RangeAttributeExplicitValueEnumTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum Delta { Down = -5, Zero = 0 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Range(typeof(Delta), "-10", "-1")]
                       Delta Parameter,
                   );
                   """;

        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", "Down") };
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
    public void NegativeLiteralEnum_ResolvesSign_OutOfRangeThrows()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeExplicitValueEnumTests>() is not TestOutputLogger<RangeAttributeExplicitValueEnumTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum Delta { Down = -5, Zero = 0 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Range(typeof(Delta), "-10", "-1")]
                       Delta Parameter,
                   );
                   """;

        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", "Zero") };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => parameterSchema.CheckCompatibility(context));
            }
        }

        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("0", "10", true)]
    [InlineData("3", "10", false)]
    public void NonLiteralMemberValue_IsEvaluatedByTheCompiler(string min, string max, bool accepted)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeExplicitValueEnumTests>() is not TestOutputLogger<RangeAttributeExplicitValueEnumTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = $$"""
                   public enum Flags { A = 1, B = A << 1 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Range(typeof(Flags), "{{min}}", "{{max}}")]
                       Flags Parameter,
                   );
                   """;

        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", "B") };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);
        var parameterSchema = catalogs.RecordSchemaCatalog.StaticDataRecordSchemata[0].ParameterSchemata[0];

        var exception = Record.Exception(() => parameterSchema.CheckCompatibility(context));

        Assert.Equal(accepted, exception is null);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void LiteralMemberAfterNonLiteralMember_Succeeds()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeExplicitValueEnumTests>() is not TestOutputLogger<RangeAttributeExplicitValueEnumTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum Flags { A = 1, B = A << 1, C = 4 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Range(typeof(Flags), "0", "10")]
                       Flags Parameter,
                   );
                   """;

        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", "C") };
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
    [InlineData("3", "3", true)]
    [InlineData("4", "10", false)]
    public void ImplicitMemberAfterNonLiteralMember_IsEvaluatedByTheCompiler(string min, string max, bool accepted)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeExplicitValueEnumTests>() is not TestOutputLogger<RangeAttributeExplicitValueEnumTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = $$"""
                   public enum Flags { A = 1, B = A << 1, C }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Range(typeof(Flags), "{{min}}", "{{max}}")]
                       Flags Parameter,
                   );
                   """;

        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", "C") };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);
        var parameterSchema = catalogs.RecordSchemaCatalog.StaticDataRecordSchemata[0].ParameterSchemata[0];

        var exception = Record.Exception(() => parameterSchema.CheckCompatibility(context));

        Assert.Equal(accepted, exception is null);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("Low", "All", "All", true)]
    [InlineData("9223372036854775808", "18446744073709551615", "All", true)]
    [InlineData("0", "10", "All", false)]
    [InlineData("High", "All", "Low", false)]
    public void UlongEnumBeyondLongRange_ComparesByUnderlyingValue(string min, string max, string cell, bool accepted)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeExplicitValueEnumTests>() is not TestOutputLogger<RangeAttributeExplicitValueEnumTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = $$"""
                   public enum Mask : ulong { Low = 1, High = 0x8000000000000000, All = 0xFFFFFFFFFFFFFFFF }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Range(typeof(Mask), "{{min}}", "{{max}}")]
                       Mask Parameter,
                   );
                   """;

        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", cell) };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);
        var parameterSchema = catalogs.RecordSchemaCatalog.StaticDataRecordSchemata[0].ParameterSchemata[0];

        var exception = Record.Exception(() => parameterSchema.CheckCompatibility(context));

        if (accepted)
        {
            Assert.Null(exception);
        }
        else
        {
            Assert.IsType<ArgumentOutOfRangeException>(exception);
        }

        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("ulong", "0", "18446744073709551616")]
    [InlineData("ulong", "-1", "10")]
    [InlineData("long", "0", "9223372036854775808")]
    public void BoundOutsideTheUnderlyingType_IsNotReadAsANumber_LikeTheGenerator(string underlyingType, string min, string max)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeExplicitValueEnumTests>() is not TestOutputLogger<RangeAttributeExplicitValueEnumTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = $$"""
                   public enum Mask : {{underlyingType}} { Low = 1 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Range(typeof(Mask), "{{min}}", "{{max}}")]
                       Mask Parameter,
                   );
                   """;

        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", "Low") };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);
        var parameterSchema = catalogs.RecordSchemaCatalog.StaticDataRecordSchemata[0].ParameterSchemata[0];

        var exception = Assert.Throws<InvalidOperationException>(() => parameterSchema.CheckCompatibility(context));

        Assert.Contains("Mask", exception.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("18446744073709551615", true)]
    [InlineData("9223372036854775807", false)]
    public void UlongKeyEnum_IntegerCellBeyondLongRange_ComparesByUnderlyingValue(string cell, bool accepted)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeExplicitValueEnumTests>() is not TestOutputLogger<RangeAttributeExplicitValueEnumTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   public enum Mask : ulong { Low = 1, High = 0x8000000000000000 }

                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [Key] [Range(typeof(Mask), "High", "18446744073709551615")]
                       Mask Parameter,
                   );
                   """;

        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", cell) };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);
        var parameterSchema = catalogs.RecordSchemaCatalog.StaticDataRecordSchemata[0].ParameterSchemata[0];

        var exception = Record.Exception(() => parameterSchema.CheckCompatibility(context));

        if (accepted)
        {
            Assert.Null(exception);
        }
        else
        {
            Assert.IsType<ArgumentOutOfRangeException>(exception);
        }

        Assert.Empty(logger.Logs);
    }
}

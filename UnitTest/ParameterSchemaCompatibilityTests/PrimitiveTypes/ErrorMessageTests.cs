using System.Globalization;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Collectors;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.ParameterSchemaCompatibilityTests.PrimitiveTypes;

public partial class ErrorMessageTests(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("bool", "invalid_value")]
    [InlineData("byte", "invalid_value")]
    [InlineData("char", "invalid_value")]
    [InlineData("decimal", "invalid_value")]
    [InlineData("double", "invalid_value")]
    [InlineData("float", "invalid_value")]
    [InlineData("int", "invalid_value")]
    [InlineData("long", "invalid_value")]
    [InlineData("sbyte", "invalid_value")]
    [InlineData("short", "invalid_value")]
    [InlineData("uint", "invalid_value")]
    [InlineData("ulong", "invalid_value")]
    [InlineData("ushort", "invalid_value")]
    public void PrimitiveTest(string type, string argument)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ErrorMessageTests>() is not TestOutputLogger<ErrorMessageTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = $"""
                    [StaticDataRecord("Test", "TestSheet")]
                    public sealed partial record MyRecord(
                        {type} Parameter,
                    );
                    """;

        var catalogs = CreateCatalogs(code, logger);

        var cells = new[]
        {
            new CellData("A1", argument)
        };

        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        var ex = Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
            {
                foreach (var parameterSchema in recordSchema.ParameterSchemata)
                {
                    parameterSchema.CheckCompatibility(context);
                }
            }
        });

        Assert.StartsWith($"Value 'invalid_value' in cell A1 ('Parameter') cannot be read as {type}.", ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("string", "invalid_value")]
    public void StringRegexTest(string type, string argument)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ErrorMessageTests>() is not TestOutputLogger<ErrorMessageTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        const string pattern = "^[A-Z]{3}$";

        // language=C#
        var code = $"""
                    [StaticDataRecord("Test", "TestSheet")]
                    public sealed partial record MyRecord(
                        [RegularExpression("{pattern}")]
                        {type} Parameter,
                    );
                    """;

        var catalogs = CreateCatalogs(code, logger);

        var cells = new[]
        {
            new CellData("A1", argument)
        };

        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        var ex = Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
            {
                foreach (var parameterSchema in recordSchema.ParameterSchemata)
                {
                    parameterSchema.CheckCompatibility(context);
                }
            }
        });

        Assert.StartsWith("Value 'invalid_value' in cell A1 ('Parameter') must match pattern '^[A-Z]{3}$'.", ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("MyEnum", "invalid_value")]
    public void EnumTest(string type, string argument)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ErrorMessageTests>() is not TestOutputLogger<ErrorMessageTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = $$"""
                     public enum MyEnum { A, B, C }

                     [StaticDataRecord("Test", "TestSheet")]
                     public sealed partial record MyRecord(
                        {{type}} Parameter,
                     );
                     """;

        var catalogs = CreateCatalogs(code, logger);

        var cells = new[]
        {
            new CellData("A1", argument)
        };

        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        var ex = Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
            {
                foreach (var parameterSchema in recordSchema.ParameterSchemata)
                {
                    parameterSchema.CheckCompatibility(context);
                }
            }
        });

        Assert.StartsWith("Value 'invalid_value' in cell A1 ('Parameter') must be a member of enum 'MyEnum'", ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("DateTime", "invalid_value")]
    public void DateTimeTest(string type, string argument)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ErrorMessageTests>() is not TestOutputLogger<ErrorMessageTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = $"""
                    [StaticDataRecord("Test", "TestSheet")]
                    public sealed partial record MyRecord(
                        [DateTimeFormat("yyyy-MM-dd HH:mm:ss.fff")]
                        {type} Parameter,
                    );
                    """;

        var catalogs = CreateCatalogs(code, logger);

        var cells = new[]
        {
            new CellData("A1", argument)
        };

        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        var ex = Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
            {
                foreach (var parameterSchema in recordSchema.ParameterSchemata)
                {
                    parameterSchema.CheckCompatibility(context);
                }
            }
        });

        Assert.StartsWith("Value 'invalid_value' in cell A1 ('Parameter') cannot be read as DateTime. Format: yyyy-MM-dd HH:mm:ss.fff (e.g. 2026-01-02 13:04:05.000)", ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("DateTimeOffset", "yyyy-MM-dd HH:mm:ss zzz", "2025-05-26 01:05:00")]
    [InlineData("DateOnly", "yyyy-MM-dd", "2025-13-40")]
    [InlineData("TimeOnly", "HH:mm", "25:61")]
    public void DateTimeFormatTypeTest(string type, string format, string argument)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ErrorMessageTests>() is not TestOutputLogger<ErrorMessageTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = $"""
                    [StaticDataRecord("Test", "TestSheet")]
                    public sealed partial record MyRecord(
                        [DateTimeFormat("{format}")]
                        {type} Parameter,
                    );
                    """;

        var catalogs = CreateCatalogs(code, logger);

        var cells = new[]
        {
            new CellData("A1", argument)
        };

        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        var ex = Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
            {
                foreach (var parameterSchema in recordSchema.ParameterSchemata)
                {
                    parameterSchema.CheckCompatibility(context);
                }
            }
        });

        Assert.StartsWith($"Value '{argument}' in cell A1 ('Parameter') cannot be read as {type}. Format: {format} (e.g. ", ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("Guid", "not-a-guid")]
    public void GuidTest(string type, string argument)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ErrorMessageTests>() is not TestOutputLogger<ErrorMessageTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = $"""
                    [StaticDataRecord("Test", "TestSheet")]
                    public sealed partial record MyRecord(
                        {type} Parameter,
                    );
                    """;

        var catalogs = CreateCatalogs(code, logger);

        var cells = new[]
        {
            new CellData("A1", argument)
        };

        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        var ex = Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
            {
                foreach (var parameterSchema in recordSchema.ParameterSchemata)
                {
                    parameterSchema.CheckCompatibility(context);
                }
            }
        });

        Assert.StartsWith($"Value '{argument}' in cell A1 ('Parameter') cannot be read as Guid.", ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("TimeSpan", "invalid_value")]
    public void TimeSpanTest(string type, string argument)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ErrorMessageTests>() is not TestOutputLogger<ErrorMessageTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = $"""
                    [StaticDataRecord("Test", "TestSheet")]
                    public sealed partial record MyRecord(
                        [TimeSpanFormat("c")]
                        {type} Parameter,
                    );
                    """;

        var catalogs = CreateCatalogs(code, logger);

        var cells = new[]
        {
            new CellData("A1", argument)
        };

        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        var ex = Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
            {
                foreach (var parameterSchema in recordSchema.ParameterSchemata)
                {
                    parameterSchema.CheckCompatibility(context);
                }
            }
        });

        Assert.StartsWith("Value 'invalid_value' in cell A1 ('Parameter') cannot be read as TimeSpan. Format: c (e.g. 3.04:05:06)", ex.Message);
        Assert.Empty(logger.Logs);
    }

    private static MetadataCatalogs CreateCatalogs(string code, ILogger logger)
    {
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);
        RecordComplianceChecker.Check(recordSchemaCatalog, logger);

        return new(recordSchemaCatalog);
    }
}

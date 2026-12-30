using System.Collections.Frozen;
using System.Collections.Immutable;
using Microsoft.Extensions.Logging;
using Sdp.Attributes;
using Sdp.Csv;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.CsvMappingBehaviorTests;

public partial class SingleColumnBrandingElementMappingTests(ITestOutputHelper testOutputHelper)
{
    public readonly record struct ItemId(int Value);

    public sealed record NpcCode([RegularExpression("^N[0-9]+$")] string Value);

    public sealed record Level([Range(1, 99)] int Value);

    public enum Grade
    {
        Normal,
        Rare,
    }

    public readonly record struct GradeId(Grade Value);

    [StaticDataRecord("SingleColumnBranding", "Array")]
    public sealed partial record ArrayRecord(
        int Id,
        [SingleColumnCollection(",")] ImmutableArray<ItemId> ItemIds);

    [StaticDataRecord("SingleColumnBranding", "Set")]
    public sealed partial record SetRecord(
        int Id,
        [SingleColumnCollection("|")] [Length(1, 3)] FrozenSet<NpcCode> Npcs);

    [StaticDataRecord("SingleColumnBranding", "Nullable")]
    public sealed partial record NullableRecord(
        int Id,
        [SingleColumnCollection(",")] [NullString("-")] ImmutableArray<ItemId?> ItemIds,
        [SingleColumnCollection(",")] [NullString("-")] FrozenSet<NpcCode?> Npcs);

    [StaticDataRecord("SingleColumnBranding", "Validated")]
    public sealed partial record ValidatedRecord(
        int Id,
        [SingleColumnCollection(",")] ImmutableArray<Level> Levels,
        [SingleColumnCollection(",")] ImmutableArray<GradeId> Grades);

    [StaticDataRecord("SingleColumnBranding", "Shared")]
    public sealed partial record SharedWrapperRecord(
        int Id,
        [SingleColumnCollection(",")] ImmutableArray<Level> Levels,
        Level Main,
        [Length(2)] ImmutableArray<Level> Steps);

    public readonly record struct Day([DateTimeFormat("yyyy-MM-dd")] DateTime Value);

    public sealed record Reward(int Count, [SingleColumnCollection("|")] FrozenSet<Day> Days);

    [StaticDataRecord("SingleColumnBranding", "Nested")]
    public sealed partial record NestedRecord(
        int Id,
        Reward Reward);

    public sealed record Bundle(int Count, [SingleColumnCollection(",")] ImmutableArray<ItemId> ItemIds);

    [StaticDataRecord("SingleColumnBranding", "SetElement")]
    public sealed partial record SetElementRecord(
        int Id,
        [Length(2)] FrozenSet<Bundle> Bundles);

    [Fact]
    public void InsideSetElement_DifferentPartsAreDifferentElements()
    {
        var logger = CreateLogger();

        var csv = "Id,Bundles[0].Count,Bundles[0].ItemIds,Bundles[1].Count,Bundles[1].ItemIds\n1,1,\"1,2\",1,\"3,4\"";

        var record = Assert.Single(CsvLoader.Parse(csv, SetElementRecord.MapFromCsvRow));
        Assert.Equal(2, record.Bundles.Count);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("\"1,2\",1,\"1,2\"")]
    [InlineData("\"1,2\",1,\"1, 2\"")]
    public void InsideSetElement_SamePartsAreDuplicateElements(string cells)
    {
        var logger = CreateLogger();

        var csv = "Id,Bundles[0].Count,Bundles[0].ItemIds,Bundles[1].Count,Bundles[1].ItemIds\n1,1," + cells;

        Assert.ThrowsAny<Exception>(() => CsvLoader.Parse(csv, SetElementRecord.MapFromCsvRow));
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void InsideNestedRecord_UsesInnerDateTimeFormat()
    {
        var logger = CreateLogger();

        var csv = "Id,Reward.Count,Reward.Days\n1,2,2026-01-01|2026-01-02";
        var record = Assert.Single(CsvLoader.Parse(csv, NestedRecord.MapFromCsvRow));

        var days = record.Reward.Days.ToList();
        Assert.Equal(2, days.Count);
        Assert.Contains(new Day(new DateTime(2026, 1, 1)), days);
        Assert.Contains(new Day(new DateTime(2026, 1, 2)), days);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Array_MapsEachPartToWrapper()
    {
        var logger = CreateLogger();

        var csv = "Id,ItemIds\n1,\"10001, 10002,10003\"\n2,";
        var records = CsvLoader.Parse(csv, ArrayRecord.MapFromCsvRow).ToList();

        Assert.Equal(2, records.Count);
        Assert.Equal([new ItemId(10001), new ItemId(10002), new ItemId(10003)], records[0].ItemIds.ToArray());
        Assert.Empty(records[1].ItemIds);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Set_MapsEachPartToWrapper()
    {
        var logger = CreateLogger();

        var csv = "Id,Npcs\n1,N1|N2";
        var record = Assert.Single(CsvLoader.Parse(csv, SetRecord.MapFromCsvRow));

        var npcs = record.Npcs.ToList();
        Assert.Equal(2, npcs.Count);
        Assert.Contains(new NpcCode("N1"), npcs);
        Assert.Contains(new NpcCode("N2"), npcs);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Set_DuplicatePart_Throws()
    {
        var logger = CreateLogger();

        var csv = "Id,Npcs\n1,N1|N1";

        Assert.ThrowsAny<Exception>(() => CsvLoader.Parse(csv, SetRecord.MapFromCsvRow));
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Set_PartCountOutOfLength_Throws()
    {
        var logger = CreateLogger();

        var csv = "Id,Npcs\n1,N1|N2|N3|N4";

        Assert.ThrowsAny<Exception>(() => CsvLoader.Parse(csv, SetRecord.MapFromCsvRow));
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void NullStringPart_MapsToNullElement()
    {
        var logger = CreateLogger();

        var csv = "Id,ItemIds,Npcs\n1,\"10001,-,10003\",\"N1,-\"";
        var record = Assert.Single(CsvLoader.Parse(csv, NullableRecord.MapFromCsvRow));

        Assert.Equal([new ItemId(10001), null, new ItemId(10003)], record.ItemIds.ToArray());
        var npcs = record.Npcs.ToList();
        Assert.Equal(2, npcs.Count);
        Assert.Contains(new NpcCode("N1"), npcs);
        Assert.Contains(null, npcs);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void InnerValueConversion_ReadsEnumNameAndNumber()
    {
        var logger = CreateLogger();

        var csv = "Id,Levels,Grades\n1,\"1,99\",\"Rare,0\"";
        var record = Assert.Single(CsvLoader.Parse(csv, ValidatedRecord.MapFromCsvRow));

        Assert.Equal([new Level(1), new Level(99)], record.Levels.ToArray());
        Assert.Equal([new GradeId(Grade.Rare), new GradeId(Grade.Normal)], record.Grades.ToArray());
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("\"1,100\",Rare")]
    [InlineData("\"1,x\",Rare")]
    public void InnerValueValidation_AppliesToEachPart(string cells)
    {
        var logger = CreateLogger();

        var csv = "Id,Levels,Grades\n1," + cells;

        Assert.ThrowsAny<Exception>(() => CsvLoader.Parse(csv, ValidatedRecord.MapFromCsvRow));
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void WrapperSharedWithOwnColumns_MapsEveryPlace()
    {
        var logger = CreateLogger();

        var csv = "Id,Levels,Main,Steps[0],Steps[1]\n1,\"1,2\",3,4,5";
        var record = Assert.Single(CsvLoader.Parse(csv, SharedWrapperRecord.MapFromCsvRow));

        Assert.Equal([new Level(1), new Level(2)], record.Levels.ToArray());
        Assert.Equal(new Level(3), record.Main);
        Assert.Equal([new Level(4), new Level(5)], record.Steps.ToArray());
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("\"1,100\",3,4,5")]
    [InlineData("\"1,2\",100,4,5")]
    [InlineData("\"1,2\",3,4,100")]
    public void WrapperSharedWithOwnColumns_ValidatesEveryPlace(string cells)
    {
        var logger = CreateLogger();

        var csv = "Id,Levels,Main,Steps[0],Steps[1]\n1," + cells;

        Assert.ThrowsAny<Exception>(() => CsvLoader.Parse(csv, SharedWrapperRecord.MapFromCsvRow));
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void InnerRegularExpression_AppliesToEachPart()
    {
        var logger = CreateLogger();

        var csv = "Id,Npcs\n1,N1|bad";

        Assert.ThrowsAny<Exception>(() => CsvLoader.Parse(csv, SetRecord.MapFromCsvRow));
        Assert.Empty(logger.Logs);
    }

    private TestOutputLogger<SingleColumnBrandingElementMappingTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        var createdLogger = factory.CreateLogger<SingleColumnBrandingElementMappingTests>();
        if (createdLogger is not TestOutputLogger<SingleColumnBrandingElementMappingTests> logger)
        {
            throw new InvalidOperationException("로거를 만들지 못했다.");
        }

        return logger;
    }
}

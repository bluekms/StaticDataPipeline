using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Sdp.Attributes;
using Sdp.Csv;
using UnitTest.Utility;
using Xunit.Abstractions;
using SdpMessages = Sdp.Resources.Messages;

namespace UnitTest.CsvMappingBehaviorTests;

public partial class NestedCollectionMappingTests(ITestOutputHelper testOutputHelper)
{
    public sealed record Stats(int Id, [Length(2)] ImmutableArray<int> Values);

    [StaticDataRecord("NestedCollection", "Inner")]
    public sealed partial record HolderRecord(int Id, Stats Data);

    [Fact]
    public void NestedRecord_WithFixedLengthCollection_Maps()
    {
        var logger = CreateLogger();

        var csv = "Id,Data.Id,Data.Values[0],Data.Values[1]\n1,7,10,20";
        var record = Assert.Single(CsvLoader.Parse(csv, HolderRecord.MapFromCsvRow));
        Assert.Equal(1, record.Id);
        Assert.Equal(7, record.Data.Id);
        Assert.Equal(2, record.Data.Values.Length);
        Assert.Equal(10, record.Data.Values[0]);
        Assert.Equal(20, record.Data.Values[1]);
        Assert.Empty(logger.Logs);
    }

    public sealed record Item(int Id, string Name);

    [StaticDataRecord("NestedCollection", "RecordSet")]
    public sealed partial record SetHolderRecord([Length(2)] FrozenSet<Item> Items);

    [Fact]
    public void FrozenSet_OfRecords_Maps()
    {
        var logger = CreateLogger();

        var csv = "Items[0].Id,Items[0].Name,Items[1].Id,Items[1].Name\n1,First,2,Second";
        var record = Assert.Single(CsvLoader.Parse(csv, SetHolderRecord.MapFromCsvRow));
        Assert.Equal(2, record.Items.Count);
        Assert.Contains(new Item(1, "First"), (IEnumerable<Item>)record.Items);
        Assert.Contains(new Item(2, "Second"), (IEnumerable<Item>)record.Items);
        Assert.Empty(logger.Logs);
    }

    public sealed record TagSet(
        int Id,
        [SingleColumnCollection(";")] ImmutableArray<int> Tags);

    [StaticDataRecord("NestedCollection", "SingleCol")]
    public sealed partial record TagHolderRecord(int Id, TagSet Data);

    [Fact]
    public void NestedRecord_WithSingleColumnCollection_Maps()
    {
        var logger = CreateLogger();

        var csv = "Id,Data.Id,Data.Tags\n1,7,10;20;30";
        var record = Assert.Single(CsvLoader.Parse(csv, TagHolderRecord.MapFromCsvRow));
        Assert.Equal(1, record.Id);
        Assert.Equal(7, record.Data.Id);
        Assert.Equal(3, record.Data.Tags.Length);
        Assert.Equal(10, record.Data.Tags[0]);
        Assert.Equal(20, record.Data.Tags[1]);
        Assert.Equal(30, record.Data.Tags[2]);
        Assert.Empty(logger.Logs);
    }

    public sealed record ScoreValue([Key] int Subject, int Point);

    public sealed record ScoreBook(
        int Id,
        [Length(2)] FrozenDictionary<int, ScoreValue> Scores);

    [StaticDataRecord("NestedCollection", "DictHolder")]
    public sealed partial record ScoreHolderRecord(int Id, ScoreBook Book);

    [Fact]
    public void NestedRecord_WithFrozenDictionary_Maps()
    {
        var logger = CreateLogger();

        var csv = "Id,Book.Id,Book.Scores[0].Subject,Book.Scores[0].Point,"
                + "Book.Scores[1].Subject,Book.Scores[1].Point\n"
                + "1,7,100,90,200,80";
        var record = Assert.Single(CsvLoader.Parse(csv, ScoreHolderRecord.MapFromCsvRow));
        Assert.Equal(1, record.Id);
        Assert.Equal(7, record.Book.Id);
        Assert.Equal(2, record.Book.Scores.Count);
        Assert.True(record.Book.Scores.ContainsKey(100));
        Assert.True(record.Book.Scores.ContainsKey(200));
        Assert.Equal(90, record.Book.Scores[100].Point);
        Assert.Equal(80, record.Book.Scores[200].Point);
        Assert.Empty(logger.Logs);
    }

    [StaticDataRecord("NestedCollection", "CollectionElementSet")]
    public sealed partial record StatsSetHolderRecord([Length(2)] FrozenSet<Stats> Entries);

    [Fact]
    public void FrozenSet_OfRecordsWithCollection_SameValues_ReportsDuplicate()
    {
        var logger = CreateLogger();

        var csv = "Entries[0].Id,Entries[0].Values[0],Entries[0].Values[1],"
                + "Entries[1].Id,Entries[1].Values[0],Entries[1].Values[1]\n"
                + "1,10,20,1,10,20";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, StatsSetHolderRecord.MapFromCsvRow));
        var inner = Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, SdpMessages.Composite.MappedDuplicateSetValue, "'1', '[10, 20]'", "Entries"), inner.Message);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void FrozenSet_OfRecordsWithCollection_DifferentCollectionValues_Maps()
    {
        var logger = CreateLogger();

        var csv = "Entries[0].Id,Entries[0].Values[0],Entries[0].Values[1],"
                + "Entries[1].Id,Entries[1].Values[0],Entries[1].Values[1]\n"
                + "1,10,20,1,10,30";
        var record = Assert.Single(CsvLoader.Parse(csv, StatsSetHolderRecord.MapFromCsvRow));
        Assert.Equal(2, record.Entries.Count);
        Assert.Empty(logger.Logs);
    }

    public sealed record StatsBox(Stats Inner);

    [StaticDataRecord("NestedCollection", "DeepCollectionElementSet")]
    public sealed partial record StatsBoxSetHolderRecord(FrozenSet<StatsBox> Boxes);

    [Fact]
    public void DynamicFrozenSet_OfRecordsWithDeeperCollection_SameValues_ReportsDuplicate()
    {
        var logger = CreateLogger();

        var csv = "Boxes[0].Inner.Id,Boxes[0].Inner.Values[0],Boxes[0].Inner.Values[1],"
                + "Boxes[1].Inner.Id,Boxes[1].Inner.Values[0],Boxes[1].Inner.Values[1]\n"
                + "1,10,20,1,10,20";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, StatsBoxSetHolderRecord.MapFromCsvRow));
        var inner = Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, SdpMessages.Composite.MappedDuplicateSetValue, "'1', '[10, 20]'", "Boxes"), inner.Message);
        Assert.Empty(logger.Logs);
    }

    public sealed record Loadout(
        int Id,
        [Length(2)] FrozenSet<int> Slots,
        [Length(1)] FrozenDictionary<int, ScoreValue> Scores);

    [StaticDataRecord("NestedCollection", "SetAndDictionaryElementSet")]
    public sealed partial record LoadoutSetHolderRecord([Length(2)] FrozenSet<Loadout> Loadouts);

    [Theory]
    [InlineData("1,3,4,100,90,1,4,3,100,90", true)]
    [InlineData("1,3,4,100,90,1,3,5,100,90", false)]
    [InlineData("1,3,4,100,90,1,3,4,100,80", false)]
    public void FrozenSet_OfRecordsWithSetAndDictionary_ComparesCollectionValues(string row, bool isDuplicate)
    {
        var logger = CreateLogger();

        var csv = "Loadouts[0].Id,Loadouts[0].Slots[0],Loadouts[0].Slots[1],Loadouts[0].Scores[0].Subject,Loadouts[0].Scores[0].Point,"
                + "Loadouts[1].Id,Loadouts[1].Slots[0],Loadouts[1].Slots[1],Loadouts[1].Scores[0].Subject,Loadouts[1].Scores[0].Point\n"
                + row;
        if (isDuplicate)
        {
            var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, LoadoutSetHolderRecord.MapFromCsvRow));
            var inner = Assert.IsType<ArgumentException>(ex.InnerException);

            // FrozenSet 은 원소를 적힌 순서로 돌려주지 않으므로 같은 원소로 만든 Set 의 순서를 기대값으로 쓴다.
            var slots = string.Join(", ", ImmutableArray.Create(4, 3).ToFrozenSet());
            var values = "'1', '[" + slots + "]', '[(100, 90)]'";
            Assert.Equal(string.Format(CultureInfo.CurrentCulture, SdpMessages.Composite.MappedDuplicateSetValue, values, "Loadouts"), inner.Message);
        }
        else
        {
            var record = Assert.Single(CsvLoader.Parse(csv, LoadoutSetHolderRecord.MapFromCsvRow));
            Assert.Equal(2, record.Loadouts.Count);
        }

        Assert.Empty(logger.Logs);
    }

    public sealed record Combo([Length(2)] ImmutableArray<int> Values);

    [StaticDataRecord("NestedCollection", "CollectionOnlyElementSet")]
    public sealed partial record ComboSetHolderRecord([Length(2)] FrozenSet<Combo> Entries);

    [Fact]
    public void FrozenSet_OfRecordsWithOnlyCollection_ReportsCollectionValues()
    {
        var logger = CreateLogger();
        using var korean = new KoreanUiCulture();

        var csv = "Entries[0].Values[0],Entries[0].Values[1],Entries[1].Values[0],Entries[1].Values[1]\n"
                + "1,2,1,2";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, ComboSetHolderRecord.MapFromCsvRow));
        var inner = Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Equal("'Entries' 컬럼에 '[1, 2]' 값이 중복되어 있습니다.", inner.Message);
        Assert.Empty(logger.Logs);
    }

    public sealed record Schedule(
        int Id,
        [Length(2)] [DateTimeFormat("yyyy-MM-dd")] ImmutableArray<DateTime> Days,
        [Length(2)] ImmutableArray<ItemId> Items);

    public sealed record ItemId(int Value);

    [StaticDataRecord("NestedCollection", "FormattedCollectionElementSet")]
    public sealed partial record ScheduleSetHolderRecord([Length(2)] FrozenSet<Schedule> Entries);

    [Fact]
    public void FrozenSet_OfRecordsWithFormattedAndWrapperCollections_ReportsValuesAsWritten()
    {
        var logger = CreateLogger();
        using var korean = new KoreanUiCulture();

        var csv = "Entries[0].Id,Entries[0].Days[0],Entries[0].Days[1],Entries[0].Items[0],Entries[0].Items[1],"
                + "Entries[1].Id,Entries[1].Days[0],Entries[1].Days[1],Entries[1].Items[0],Entries[1].Items[1]\n"
                + "7,2026-01-02,2026-03-04,5,6,7,2026-01-02,2026-03-04,5,6";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, ScheduleSetHolderRecord.MapFromCsvRow));
        var inner = Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Equal("'Entries' 컬럼에 '7', '[2026-01-02, 2026-03-04]', '[5, 6]' 값이 중복되어 있습니다.", inner.Message);
        Assert.Empty(logger.Logs);
    }

    public sealed record Route(int Id, [Length(2)] ImmutableArray<int> Stops);

    public sealed record Fare([Key] Route Route, int Price);

    [StaticDataRecord("NestedCollection", "CollectionKeyDictionary")]
    public sealed partial record FareHolderRecord([Length(2)] FrozenDictionary<Route, Fare> Fares);

    [Fact]
    public void FrozenDictionary_KeyRecordWithCollection_SameValues_ReportsDuplicate()
    {
        var logger = CreateLogger();

        var csv = "Fares[0].Route.Id,Fares[0].Route.Stops[0],Fares[0].Route.Stops[1],Fares[0].Price,"
                + "Fares[1].Route.Id,Fares[1].Route.Stops[0],Fares[1].Route.Stops[1],Fares[1].Price\n"
                + "1,10,20,500,1,10,20,700";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, FareHolderRecord.MapFromCsvRow));
        var inner = Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, SdpMessages.Composite.MappedDuplicateDictionaryKey, "'1', '[10, 20]'", "Fares"), inner.Message);
        Assert.Empty(logger.Logs);
    }

    [StaticDataRecord("NestedCollection", "DynamicCollectionKeyDictionary")]
    public sealed partial record DynamicFareHolderRecord(FrozenDictionary<Route, Fare> Fares);

    [Fact]
    public void DynamicFrozenDictionary_KeyRecordWithCollection_ReportsCollectionValues()
    {
        var logger = CreateLogger();
        using var korean = new KoreanUiCulture();

        var csv = "Fares[0].Route.Id,Fares[0].Route.Stops[0],Fares[0].Route.Stops[1],Fares[0].Price,"
                + "Fares[1].Route.Id,Fares[1].Route.Stops[0],Fares[1].Route.Stops[1],Fares[1].Price\n"
                + "1,10,20,500,1,10,20,700";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, DynamicFareHolderRecord.MapFromCsvRow));
        var inner = Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Equal("'Fares' 컬럼에 '1', '[10, 20]' 키가 중복되어 있습니다.", inner.Message);
        Assert.Empty(logger.Logs);
    }

    public sealed record IdOnlyEquality(int Id, [Length(1)] FrozenSet<Stats> Entries)
    {
        public bool Equals(IdOnlyEquality? other)
        {
            return other is not null && other.Id == Id;
        }

        public override int GetHashCode()
        {
            return Id;
        }
    }

    [StaticDataRecord("NestedCollection", "DeclaredEqualsElementSet")]
    public sealed partial record IdOnlyEqualitySetHolderRecord([Length(2)] FrozenSet<IdOnlyEquality> Items);

    [Fact]
    public void FrozenSet_OfRecordsDeclaringEquals_UsesDeclaredEquals()
    {
        var logger = CreateLogger();

        var csv = "Items[0].Id,Items[0].Entries[0].Id,Items[0].Entries[0].Values[0],Items[0].Entries[0].Values[1],"
                + "Items[1].Id,Items[1].Entries[0].Id,Items[1].Entries[0].Values[0],Items[1].Entries[0].Values[1]\n"
                + "1,7,10,20,1,8,10,30";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, IdOnlyEqualitySetHolderRecord.MapFromCsvRow));
        var inner = Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, SdpMessages.Composite.MappedDuplicateSetValue, "'1', '[(8, [10, 30])]'", "Items"), inner.Message);
        Assert.Empty(logger.Logs);
    }

    private TestOutputLogger<NestedCollectionMappingTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<NestedCollectionMappingTests>()
            is not TestOutputLogger<NestedCollectionMappingTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}

using System.Collections.Frozen;
using System.Collections.Immutable;
using Microsoft.Extensions.Logging;
using Sdp.Attributes;
using Sdp.Csv;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.CsvMappingBehaviorTests;

public partial class LengthRangeMappingTests(ITestOutputHelper testOutputHelper)
{
    [StaticDataRecord("LengthRange", "Tags")]
    public sealed partial record TagsRecord(
        int Id,
        [SingleColumnCollection(",")][Length(2, 4)] ImmutableArray<string> Tags);

    [Theory]
    [InlineData("a,b", 2)]
    [InlineData("a,b,c", 3)]
    [InlineData("a,b,c,d", 4)]
    public void CountWithinRange_Maps(string cell, int expectedCount)
    {
        var logger = CreateLogger();

        var csv = $"Id,Tags\n1,\"{cell}\"";
        var record = Assert.Single(CsvLoader.Parse(csv, TagsRecord.MapFromCsvRow));
        Assert.Equal(expectedCount, record.Tags.Length);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void CountBelowMin_Throws()
    {
        var logger = CreateLogger();

        var csv = "Id,Tags\n1,a";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, TagsRecord.MapFromCsvRow));
        Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void CountAboveMax_Throws()
    {
        var logger = CreateLogger();

        var csv = "Id,Tags\n1,\"a,b,c,d,e\"";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, TagsRecord.MapFromCsvRow));
        Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Empty(logger.Logs);
    }

    [StaticDataRecord("LengthRange", "TagSet")]
    public sealed partial record TagSetRecord(
        int Id,
        [SingleColumnCollection(",")][Length(2, 4)] FrozenSet<string> Tags);

    [Theory]
    [InlineData("a,b", 2)]
    [InlineData("a,b,c", 3)]
    [InlineData("a,b,c,d", 4)]
    public void FrozenSetCountWithinRange_Maps(string cell, int expectedCount)
    {
        var logger = CreateLogger();

        var csv = $"Id,Tags\n1,\"{cell}\"";
        var record = Assert.Single(CsvLoader.Parse(csv, TagSetRecord.MapFromCsvRow));
        Assert.Equal(expectedCount, record.Tags.Count);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void FrozenSetWithDuplicate_Throws()
    {
        var logger = CreateLogger();

        var csv = "Id,Tags\n1,\"a,b,a\"";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, TagSetRecord.MapFromCsvRow));
        Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Empty(logger.Logs);
    }

    [StaticDataRecord("LengthRange", "Scores")]
    public sealed partial record ScoresRecord(
        int Id,
        [Length(2, 4)] ImmutableArray<int> Scores);

    [Theory]
    [InlineData("Id,Scores[0],Scores[1]\n1,10,20", 2)]
    [InlineData("Id,Scores[0],Scores[1],Scores[2],Scores[3]\n1,10,20,30,40", 4)]
    public void MultiColumnCountWithinRange_Maps(string csv, int expectedCount)
    {
        var logger = CreateLogger();

        var record = Assert.Single(CsvLoader.Parse(csv, ScoresRecord.MapFromCsvRow));
        Assert.Equal(expectedCount, record.Scores.Length);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void MultiColumnCountBelowMin_ReportsMissingColumn()
    {
        var logger = CreateLogger();

        var csv = "Id,Scores[0]\n1,10";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, ScoresRecord.MapFromCsvRow));
        var inner = Assert.IsType<CsvHeaderException>(ex.InnerException);
        Assert.Contains("Scores[1]", inner.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void MultiColumnCountAboveMax_ReportsExcessColumn()
    {
        var logger = CreateLogger();

        var csv = "Id,Scores[0],Scores[1],Scores[2],Scores[3],Scores[4]\n1,10,20,30,40,50";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, ScoresRecord.MapFromCsvRow));
        var inner = Assert.IsType<CsvHeaderException>(ex.InnerException);
        Assert.Contains("Scores[4]", inner.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [StaticDataRecord("LengthRange", "OptionalScores")]
    public sealed partial record OptionalScoresRecord(
        int Id,
        [Length(0, 2)] ImmutableArray<int> Scores);

    [Fact]
    public void MultiColumnMinimumZero_AllowsNoColumn()
    {
        var logger = CreateLogger();

        var csv = "Id\n1";
        var record = Assert.Single(CsvLoader.Parse(csv, OptionalScoresRecord.MapFromCsvRow));
        Assert.Empty(record.Scores);
        Assert.Empty(logger.Logs);
    }

    [StaticDataRecord("LengthRange", "Pair")]
    public sealed partial record PairRecord(
        int Id,
        [SingleColumnCollection(",")][Length(2)] ImmutableArray<string> Pair);

    [Theory]
    [InlineData("a,b", true)]
    [InlineData("a", false)]
    [InlineData("a,b,c", false)]
    public void SingleColumnExactLength_AcceptsOnlyThatCount(string cell, bool isValid)
    {
        var logger = CreateLogger();

        var csv = $"Id,Pair\n1,\"{cell}\"";
        if (isValid)
        {
            var record = Assert.Single(CsvLoader.Parse(csv, PairRecord.MapFromCsvRow));
            Assert.Equal(2, record.Pair.Length);
        }
        else
        {
            var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, PairRecord.MapFromCsvRow));
            Assert.IsType<ArgumentException>(ex.InnerException);
        }

        Assert.Empty(logger.Logs);
    }

    private TestOutputLogger<LengthRangeMappingTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<LengthRangeMappingTests>() is not TestOutputLogger<LengthRangeMappingTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}

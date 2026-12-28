using System.Collections.Frozen;
using System.Collections.Immutable;
using Microsoft.Extensions.Logging;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.ForeignKeyTests;

public partial class ForeignKeyEnumColumnToEnumKeyTests(ITestOutputHelper testOutputHelper)
{
    private TestOutputLogger<ForeignKeyEnumColumnToEnumKeyTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ForeignKeyEnumColumnToEnumKeyTests>()
            is not TestOutputLogger<ForeignKeyEnumColumnToEnumKeyTests> logger)
        {
            throw new InvalidOperationException("로거를 만들지 못했습니다.");
        }

        return logger;
    }

    private enum FooKey : long
    {
    }

    private enum Grade
    {
        Low = 1,
        High = 2,
    }

    [StaticDataRecord("Foo", "Sheet1")]
    private sealed partial record FooRecord([Key] FooKey Id, string Name);

    [StaticDataRecord("OldFoo", "Sheet1")]
    private sealed partial record OldFooRecord([Key] FooKey Id, string Name);

    [StaticDataRecord("Grade", "Sheet1")]
    private sealed partial record GradeRecord([Key] Grade Id, string Name);

    // Grade 가 키가 아닌 컬럼이다. 셀에는 멤버 이름만 적힌다.
    [StaticDataRecord("Tier", "Sheet1")]
    private sealed partial record TierRecord([Key] int Id, Grade Grade);

    [StaticDataRecord("TierRef", "Sheet1")]
    private sealed partial record TierRefRecord([Key] int Id, [ForeignKey("Tier", "Grade")] Grade Tier);

    private sealed record FooLink([ForeignKey("Foo", "Id")] FooKey Foo, int Count);

    [StaticDataRecord("Ref", "Sheet1")]
    private sealed partial record RefRecord(
        [Key] int Id,
        [ForeignKey("Foo", "Id")] FooKey Foo,
        [NullString("")] [ForeignKey("Foo", "Id")] FooKey? Spare,
        [Length(2)] [ForeignKey("Foo", "Id")] ImmutableArray<FooKey> Foos,
        [SingleColumnCollection("|")] [ForeignKey("Grade", "Id")] FrozenSet<Grade> Grades,
        [SingleColumnCollection("|")] ImmutableArray<Grade> Ranks, // 외래 키가 아니라 멤버 이름만 받는다
        FooLink Link,
        int Kind,
        [SwitchForeignKey(nameof(Kind), "1", "Foo", "Id")]
        [SwitchForeignKey(nameof(Kind), "2", "OldFoo", "Id")]
        FooKey Target);

    private partial class FooTable(ImmutableArray<FooRecord> records)
        : StaticDataTable<FooRecord>(records);

    private partial class OldFooTable(ImmutableArray<OldFooRecord> records)
        : StaticDataTable<OldFooRecord>(records);

    private partial class GradeTable(ImmutableArray<GradeRecord> records)
        : StaticDataTable<GradeRecord>(records);

    private partial class RefTable(ImmutableArray<RefRecord> records)
        : StaticDataTable<RefRecord>(records);

    private partial class TierTable(ImmutableArray<TierRecord> records)
        : StaticDataTable<TierRecord>(records);

    private partial class TierRefTable(ImmutableArray<TierRefRecord> records)
        : StaticDataTable<TierRefRecord>(records);

    private partial class EnumToEnumStaticData(ILogger logger)
        : StaticDataManager<EnumToEnumStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(
            FooTable Foo,
            OldFooTable OldFoo,
            GradeTable Grade,
            RefTable Ref,
            TierTable Tier,
            TierRefTable TierRef);
    }

    private const string FooCsv =
        """
        Id,Name
        1,One
        5000000000,FiveBillion
        """;

    private const string OldFooCsv =
        """
        Id,Name
        77,Old
        """;

    // 멤버 이름(Low)과 멤버에 없는 숫자(7)가 키다.
    private const string GradeCsv =
        """
        Id,Name
        Low,Lowest
        7,Seventh
        """;

    private const string RefHeader = "Id,Foo,Spare,Foos[0],Foos[1],Grades,Ranks,Link.Foo,Link.Count,Kind,Target\n";

    private const string ValidRefCsv =
        RefHeader +
        "1,5000000000,,1,5000000000,Low|7,Low|High,1,3,1,5000000000\n" +
        "2,1,5000000000,1,1,7|1,High,5000000000,4,2,77";

    private static CsvTestDirectory CreateDirectory(string refCsv)
    {
        var dir = new CsvTestDirectory();
        dir.Write("Foo.Sheet1.csv", FooCsv);
        dir.Write("OldFoo.Sheet1.csv", OldFooCsv);
        dir.Write("Grade.Sheet1.csv", GradeCsv);
        dir.Write("Ref.Sheet1.csv", refCsv);
        dir.Write("Tier.Sheet1.csv", "Id,Grade\n1,Low\n2,High");
        dir.Write("TierRef.Sheet1.csv", "Id,Tier\n1,Low\n2,High");

        return dir;
    }

    [Fact]
    public async Task Load_EnumColumnsPointingAtEnumKeysByNumber_ReadsTheEnumType()
    {
        var logger = CreateLogger();

        using var dir = CreateDirectory(ValidRefCsv);

        var staticData = new EnumToEnumStaticData(logger);
        await staticData.LoadAsync(dir.Path);

        var first = staticData.Current.Ref.Records[0];
        Assert.Equal((FooKey)5000000000, first.Foo);
        Assert.Null(first.Spare);
        Assert.Equal(new[] { (FooKey)1, (FooKey)5000000000 }, first.Foos);
        Assert.Equal([Grade.Low, (Grade)7], first.Grades.Order());
        Assert.Equal(new[] { Grade.Low, Grade.High }, first.Ranks);
        Assert.Equal((FooKey)1, first.Link.Foo);
        Assert.Equal((FooKey)5000000000, first.Target);

        var second = staticData.Current.Ref.Records[1];
        Assert.Equal((FooKey)5000000000, second.Spare);
        Assert.Equal([Grade.Low, (Grade)7], second.Grades.Order());
        Assert.Equal((FooKey)77, second.Target);
        Assert.Empty(logger.Logs);
    }

    // 숫자는 받지만 가리키는 키가 없으면 외래 키 검사가 거부한다.
    [Theory]
    [InlineData("1,2,,1,1,Low,Low,1,3,1,1", "Foo", "2")]
    [InlineData("1,1,3,1,1,Low,Low,1,3,1,1", "Spare", "3")]
    [InlineData("1,1,,1,9,Low,Low,1,3,1,1", "Foos[1]", "9")]
    [InlineData("1,1,,1,1,Low|8,Low,1,3,1,1", "Grades", "8")]
    [InlineData("1,1,,1,1,High,Low,1,3,1,1", "Grades", "High")]
    [InlineData("1,1,,1,1,Low,Low,4,3,1,1", "Foo", "4")]
    [InlineData("1,1,,1,1,Low,Low,1,3,1,77", "Target", "77")]
    [InlineData("1,1,,1,1,Low,Low,1,3,2,1", "Target", "1")]
    public async Task Load_EnumColumnNumberMissingFromEnumKeys_ThrowsAggregateException(
        string row,
        string expectedColumn,
        string expectedValue)
    {
        var logger = CreateLogger();

        using var dir = CreateDirectory(RefHeader + row);

        var staticData = new EnumToEnumStaticData(logger);

        var ex = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        var inner = Assert.Single(ex.InnerExceptions);
        Assert.Contains(expectedColumn, inner.Message, StringComparison.Ordinal);
        Assert.Contains("'" + expectedValue + "'", inner.Message, StringComparison.Ordinal);
        Assert.Single(logger.Logs);
    }

    // 외래 키 enum 컬럼도 정수가 아닌 글자는 받지 않고, 외래 키가 아닌 enum 컬렉션은 같은 enum 이어도 숫자를 받지 않는다.
    [Theory]
    [InlineData("1,abc,,1,1,Low,Low,1,3,1,1", "Foo", "abc")]
    [InlineData("1,1,,1,1.5,Low,Low,1,3,1,1", "Foos[1]", "1.5")]
    [InlineData("1, 1,,1,1,Low,Low,1,3,1,1", "Foo", " 1")]
    [InlineData("1,1,,1,1,Low,Low|7,1,3,1,1", "Ranks", "7")]
    public async Task Load_CellThatIsNotReadAsTheEnum_Throws(string row, string expectedColumn, string expectedValue)
    {
        var logger = CreateLogger();

        using var dir = CreateDirectory(RefHeader + row);

        var staticData = new EnumToEnumStaticData(logger);

        var ex = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        var inner = Assert.Single(ex.InnerExceptions);
        Assert.Contains("'" + expectedColumn + "'", inner.Message, StringComparison.Ordinal);
        Assert.Contains("'" + expectedValue + "'", inner.Message, StringComparison.Ordinal);
        Assert.Single(logger.Logs);
    }

    [Fact]
    public async Task Load_KeyEnumCellThatIsNotReadAsTheEnum_ThrowsNamingTheEnum()
    {
        var logger = CreateLogger();

        using var dir = CreateDirectory(ValidRefCsv);
        dir.Write("Grade.Sheet1.csv", "Id,Name\nLow,Lowest\n7,Seventh\nTop,Highest");

        var staticData = new EnumToEnumStaticData(logger);

        var ex = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        var inner = Assert.Single(ex.InnerExceptions);
        Assert.Contains("'Id'", inner.Message, StringComparison.Ordinal);
        Assert.Contains("'Top'", inner.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(Grade) + "'", inner.Message, StringComparison.Ordinal);
        Assert.Contains("(int)", inner.Message, StringComparison.Ordinal);
        Assert.Single(logger.Logs);
    }

    // 가리키는 컬럼이 키가 아니면 그 컬럼에는 선언한 멤버만 있으므로, 멤버로 선언하지 않은 숫자는 외래 키 검사가 거부한다.
    [Theory]
    [InlineData("7")]
    [InlineData("0")]
    public async Task Load_UndefinedNumberPointingAtNonKeyEnumColumn_ThrowsAggregateException(string cell)
    {
        var logger = CreateLogger();

        using var dir = CreateDirectory(ValidRefCsv);
        dir.Write("TierRef.Sheet1.csv", "Id,Tier\n1," + cell);

        var staticData = new EnumToEnumStaticData(logger);

        var ex = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        var inner = Assert.Single(ex.InnerExceptions);
        Assert.Contains("TierRefRecord[Id=1].Tier", inner.Message, StringComparison.Ordinal);
        Assert.Contains("'" + cell + "'", inner.Message, StringComparison.Ordinal);
        Assert.Contains("Tier.Grade", inner.Message, StringComparison.Ordinal);
        Assert.Single(logger.Logs);
    }
}

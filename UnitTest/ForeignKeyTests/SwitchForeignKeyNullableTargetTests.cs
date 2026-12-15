using System.Collections.Immutable;
using Microsoft.Extensions.Logging;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.ForeignKeyTests;

public partial class SwitchForeignKeyNullableTargetTests(ITestOutputHelper testOutputHelper)
{
    private TestOutputLogger<SwitchForeignKeyNullableTargetTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<SwitchForeignKeyNullableTargetTests>()
            is not TestOutputLogger<SwitchForeignKeyNullableTargetTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }

    private enum LinkKind
    {
        Direct,
        Backup,
        Mirror,
    }

    private enum AliasKind
    {
        Alias,
    }

    [StaticDataRecord("Node", "Sheet1")]
    private sealed partial record NodeRecord(
        [Key] int Id,
        [NullString("")] int? BackupId,
        [NullString("")] NodeRecord.NodeCode? Mirror,
        [NullString("")] string? Alias)
    {
        public readonly record struct NodeCode(int Value);
    }

    // TargetId 는 non-nullable 이고, Backup 과 Mirror 갈래의 타겟 컬럼은 nullable 이다.
    [StaticDataRecord("Link", "Sheet1")]
    private sealed partial record LinkRecord(
        int Id,
        LinkKind Kind,
        [SwitchForeignKey(nameof(Kind), "Direct", "Node", "Id")]
        [SwitchForeignKey(nameof(Kind), "Backup", "Node", "BackupId")]
        [SwitchForeignKey(nameof(Kind), "Mirror", "Node", "Mirror")]
        int TargetId);

    [StaticDataRecord("AliasLink", "Sheet1")]
    private sealed partial record AliasLinkRecord(
        int Id,
        AliasKind Kind,
        [SwitchForeignKey(nameof(Kind), "Alias", "Node", "Alias")] string TargetAlias);

    private sealed partial class NodeTable(ImmutableArray<NodeRecord> records)
        : StaticDataTable<NodeRecord>(records);

    private sealed partial class LinkTable(ImmutableArray<LinkRecord> records)
        : StaticDataTable<LinkRecord>(records);

    private sealed partial class AliasLinkTable(ImmutableArray<AliasLinkRecord> records)
        : StaticDataTable<AliasLinkRecord>(records);

    private sealed partial class NullableTargetStaticData(ILogger logger)
        : StaticDataManager<NullableTargetStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(
            NodeTable Node,
            LinkTable Link,
            AliasLinkTable AliasLink);
    }

    // BackupId 는 2, 1 이고 Mirror 는 3 하나, Alias 는 first, third 다. 2번 행은 셋 다 비어 있다.
    private const string NodeCsv =
        """
        Id,BackupId,Mirror,Alias
        1,2,3,first
        2,,,
        3,1,,third
        """;

    private const string ValidLinkCsv =
        """
        Id,Kind,TargetId
        1,Direct,2
        2,Backup,1
        3,Mirror,3
        """;

    private const string ValidAliasLinkCsv =
        """
        Id,Kind,TargetAlias
        1,Alias,third
        """;

    private static CsvTestDirectory CreateDirectory(string linkCsv, string aliasLinkCsv)
    {
        var dir = new CsvTestDirectory();
        dir.Write("Node.Sheet1.csv", NodeCsv);
        dir.Write("Link.Sheet1.csv", linkCsv);
        dir.Write("AliasLink.Sheet1.csv", aliasLinkCsv);

        return dir;
    }

    [Fact]
    public async Task Load_NonNullableColumnPointingAtNullableTargets_Succeeds()
    {
        var logger = CreateLogger();

        using var dir = CreateDirectory(ValidLinkCsv, ValidAliasLinkCsv);

        var staticData = new NullableTargetStaticData(logger);
        await staticData.LoadAsync(dir.Path);

        Assert.Equal(3, staticData.Current.Link.Records.Length);
        Assert.Single(staticData.Current.AliasLink.Records);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("Id,Kind,TargetId\n1,Backup,3", ValidAliasLinkCsv, "TargetId", "3")]
    [InlineData("Id,Kind,TargetId\n1,Mirror,1", ValidAliasLinkCsv, "TargetId", "1")]
    [InlineData(ValidLinkCsv, "Id,Kind,TargetAlias\n1,Alias,second", "TargetAlias", "second")]
    public async Task Load_ValueMissingFromNullableTarget_ThrowsAggregateException(
        string linkCsv,
        string aliasLinkCsv,
        string expectedColumn,
        string expectedValue)
    {
        var logger = CreateLogger();

        using var dir = CreateDirectory(linkCsv, aliasLinkCsv);

        var staticData = new NullableTargetStaticData(logger);

        var ex = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        var inner = Assert.Single(ex.InnerExceptions);
        Assert.Contains(expectedColumn, inner.Message, StringComparison.Ordinal);
        Assert.Contains("'" + expectedValue + "'", inner.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }
}

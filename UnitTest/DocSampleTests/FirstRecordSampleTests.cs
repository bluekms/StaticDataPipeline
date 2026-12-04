using Sdp.Attributes;
using Sdp.Csv;

namespace UnitTest.DocSampleTests;

// Docs/ko/03-usage/03-first-record.md 의 ItemRecord 예제를 검증한다.
public partial class FirstRecordSampleTests
{
    private enum ItemCategory
    {
        Consumable,
        Weapon,
        Armor,
    }

    [StaticDataRecord("GameItems", "Items")]
    private sealed partial record ItemRecord(
        int Id,
        string Name,
        [ColumnName("Cost")][Range(0, 1_000_000)] int Price,
        ItemCategory Category);

    private const string ItemsCsv =
        """
        Id,Name,Cost,Category
        1,Potion,100,Consumable
        2,Sword,5000,Weapon
        3,Shield,4000,Armor
        """;

    private static readonly int[] ExpectedIds = [1, 2, 3];

    [Fact]
    public void Parse_ConceptualCsv_ReturnsThreeItems()
    {
        var records = CsvLoader.Parse(ItemsCsv, ItemRecord.MapFromCsvRow);
        Assert.Equal(3, records.Length);

        Assert.Equal(1, records[0].Id);
        Assert.Equal("Potion", records[0].Name);
        Assert.Equal(100, records[0].Price);
        Assert.Equal(ItemCategory.Consumable, records[0].Category);

        Assert.Equal(ItemCategory.Weapon, records[1].Category);
        Assert.Equal(ItemCategory.Armor, records[2].Category);
    }

    [Fact]
    public void Parse_PriceOutOfRange_Throws()
    {
        var csv =
            """
            Id,Name,Cost,Category
            1,Potion,1000001,Consumable
            """;

        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, ItemRecord.MapFromCsvRow));
        Assert.IsType<ArgumentOutOfRangeException>(ex.InnerException);
    }

    [Fact]
    public void Parse_PreservesRowOrder()
    {
        var records = CsvLoader.Parse(ItemsCsv, ItemRecord.MapFromCsvRow);
        Assert.Equal(ExpectedIds, records.Select(x => x.Id).ToArray());
    }
}

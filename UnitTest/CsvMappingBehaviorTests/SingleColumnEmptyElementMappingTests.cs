using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Globalization;
using Sdp.Attributes;
using Sdp.Csv;

namespace UnitTest.CsvMappingBehaviorTests;

// 같은 선언과 셀을 추출 쪽에서 보는 테스트는
// ParameterSchemaCompatibilityTests/CollectionParameterSchemaTests/SingleColumnEmptyElementTests 다.
public sealed partial class SingleColumnEmptyElementMappingTests : IDisposable
{
    private readonly CultureInfo savedCulture;

    public SingleColumnEmptyElementMappingTests()
    {
        savedCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
    }

    public void Dispose()
    {
        CultureInfo.CurrentUICulture = savedCulture;
    }

    [StaticDataRecord("ScEmpty", "Names")]
    public sealed partial record NamesRecord([SingleColumnCollection(",")] ImmutableArray<string> Values);

    [StaticDataRecord("ScEmpty", "NameSet")]
    public sealed partial record NameSetRecord([SingleColumnCollection(",")] FrozenSet<string> Values);

    [StaticDataRecord("ScEmpty", "NullableNames")]
    public sealed partial record NullableNamesRecord(
        [SingleColumnCollection(",")][NullString("")] ImmutableArray<string?> Values);

    [StaticDataRecord("ScEmpty", "DashNameSet")]
    public sealed partial record DashNameSetRecord(
        [SingleColumnCollection(",")][NullString("-")] FrozenSet<string?> Values);

    [StaticDataRecord("ScEmpty", "NullableNameSet")]
    public sealed partial record NullableNameSetRecord(
        [SingleColumnCollection(",")][NullString("")] FrozenSet<string?> Values);

    [StaticDataRecord("ScEmpty", "ThreeNames")]
    public sealed partial record ThreeNamesRecord(
        [SingleColumnCollection(",")][CountRange(3, 3)] ImmutableArray<string> Values);

    [StaticDataRecord("ScEmpty", "TwoNames")]
    public sealed partial record TwoNamesRecord(
        [SingleColumnCollection(",")][CountRange(1, 2)] ImmutableArray<string> Values);

    [StaticDataRecord("ScEmpty", "FilledNames")]
    public sealed partial record FilledNamesRecord(
        [SingleColumnCollection(",")][RegularExpression(".+")] ImmutableArray<string> Values);

    [StaticDataRecord("ScEmpty", "FilledNameSet")]
    public sealed partial record FilledNameSetRecord(
        [SingleColumnCollection(",")][RegularExpression(".+")] FrozenSet<string> Values);

    [StaticDataRecord("ScEmpty", "Numbers")]
    public sealed partial record NumbersRecord([SingleColumnCollection(",")] ImmutableArray<int> Values);

    [StaticDataRecord("ScEmpty", "NumberSet")]
    public sealed partial record NumberSetRecord([SingleColumnCollection(",")] FrozenSet<int> Values);

    [Theory]
    [InlineData("A,,B", new[] { "A", "", "B" })]
    [InlineData("A, ,B", new[] { "A", "", "B" })]
    [InlineData(",A", new[] { "", "A" })]
    [InlineData("A,", new[] { "A", "" })]
    [InlineData(",", new[] { "", "" })]
    public void Array_EmptyStringElement_IsLoadedAsEmptyString(string cell, string[] expected)
    {
        var record = Assert.Single(CsvLoader.Parse(Csv(cell), NamesRecord.MapFromCsvRow));

        Assert.Equal(expected, record.Values);
    }

    [Fact]
    public void Set_OneEmptyStringElement_IsLoaded()
    {
        var record = Assert.Single(CsvLoader.Parse(Csv("A,,B"), NameSetRecord.MapFromCsvRow));

        Assert.Equal(3, record.Values.Count);
        Assert.Contains(string.Empty, record.Values.Items);
    }

    [Fact]
    public void Array_EmptyElementEqualToNullString_IsNull()
    {
        var record = Assert.Single(CsvLoader.Parse(Csv("A,,B"), NullableNamesRecord.MapFromCsvRow));

        Assert.Equal(new[] { "A", null, "B" }, record.Values);
    }

    [Fact]
    public void Set_EmptyStringAndNull_AreDifferentElements()
    {
        var record = Assert.Single(CsvLoader.Parse(Csv("A,,-"), DashNameSetRecord.MapFromCsvRow));

        Assert.Equal(3, record.Values.Count);
        Assert.Contains(string.Empty, record.Values.Items);
        Assert.Contains(null, record.Values.Items);
    }

    [Fact]
    public void CountRange_CountsEmptyElement()
    {
        var record = Assert.Single(CsvLoader.Parse(Csv("A,,B"), ThreeNamesRecord.MapFromCsvRow));

        Assert.Equal(3, record.Values.Length);
    }

    [Theory]
    [InlineData("1,,2")]
    [InlineData("1, ,2")]
    public void Array_EmptyElementOfNonStringType_IsRejected(string cell)
    {
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(Csv(cell), NumbersRecord.MapFromCsvRow));

        Assert.Contains("Value '' in column 'Values' cannot be read as int.", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Set_EmptyElementOfNonStringType_IsRejected()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(Csv("1,,2"), NumberSetRecord.MapFromCsvRow));

        Assert.Contains("Value '' in column 'Values' cannot be read as int.", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Set_TwoEmptyStringElements_AreDuplicate()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(Csv("A,,,B"), NameSetRecord.MapFromCsvRow));

        Assert.Contains("Duplicate value", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Set_TwoNullElements_AreDuplicate()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(Csv("A,,,B"), NullableNameSetRecord.MapFromCsvRow));

        Assert.Contains("Duplicate value", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CountRange_EmptyElementOverMax_IsRejected()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(Csv("A,,B"), TwoNamesRecord.MapFromCsvRow));

        Assert.Contains("contains 3 element(s)", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Array_RegularExpression_RejectsEmptyElement()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(Csv("A,,B"), FilledNamesRecord.MapFromCsvRow));

        Assert.Contains("Value '' in column 'Values' must match pattern '.+'.", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Set_RegularExpression_RejectsEmptyElement()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(Csv("A,,B"), FilledNameSetRecord.MapFromCsvRow));

        Assert.Contains("Value '' in column 'Values' must match pattern '.+'.", exception.Message, StringComparison.Ordinal);
    }

    private static string Csv(string cell)
    {
        return $"Values\n\"{cell}\"";
    }
}

using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SchemaInfoScanner.Collectors;

namespace UnitTest.RecordScanTests;

public class EnumMemberValueResolverTests
{
    [Theory]
    [InlineData("Low", "1")]
    [InlineData("High", "9223372036854775808")]
    [InlineData("AfterHigh", "9223372036854775809")]
    [InlineData("All", "18446744073709551615")]
    public void UlongEnum_ResolvesTheWholeUlongRange(string memberName, string expected)
    {
        // language=C#
        var code = """
                   public enum Mask : ulong { Low = 1, High = 0x8000000000000000, AfterHigh, All = ulong.MaxValue }
                   """;

        var value = EnumMemberValueResolver.Resolve(FindEnum(code), memberName, "Range");

        Assert.Equal(Int128.Parse(expected, CultureInfo.InvariantCulture), value);
    }

    [Theory]
    [InlineData("Min", "-9223372036854775808")]
    [InlineData("Down", "-5")]
    [InlineData("AfterDown", "-4")]
    public void SignedEnum_KeepsNegativeValues(string memberName, string expected)
    {
        // language=C#
        var code = """
                   public enum Delta : long { Min = long.MinValue, Down = -5, AfterDown }
                   """;

        var value = EnumMemberValueResolver.Resolve(FindEnum(code), memberName, "Range");

        Assert.Equal(Int128.Parse(expected, CultureInfo.InvariantCulture), value);
    }

    [Theory]
    [InlineData("Range")]
    [InlineData("GreaterThanOrEqual")]
    public void UnreadableMemberValue_MessageNamesTheCheckedAttribute(string attributeName)
    {
        // language=C#
        var code = """
                   public enum Broken { A = 1, B = Missing }
                   """;

        var exception = Assert.Throws<InvalidOperationException>(() => EnumMemberValueResolver.Resolve(FindEnum(code), "B", attributeName));

        Assert.Contains("'B'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("[" + attributeName + "]", exception.Message, StringComparison.Ordinal);
    }

    private static INamedTypeSymbol FindEnum(string code)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        var references = new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) };
        var compilation = CSharpCompilation.Create("Test", [syntaxTree], references);
        var semanticModel = compilation.GetSemanticModel(syntaxTree);
        var enumSyntax = syntaxTree.GetRoot()
            .DescendantNodes()
            .OfType<EnumDeclarationSyntax>()
            .First();
        var symbol = semanticModel.GetDeclaredSymbol(enumSyntax);
        if (symbol is null)
        {
            throw new InvalidOperationException("enum 선언을 찾지 못했다.");
        }

        return symbol;
    }
}

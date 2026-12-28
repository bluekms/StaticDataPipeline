using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Sdp.SourceGenerator.Generators;

internal sealed record EnumCellCase(string MemberName, string? NumericLabel);

internal static partial class CsvMapperEmitter
{
    // Enum.Parse(TryParse) 는 AOT 빌드 시점에 리플렉션이 제거되어 동작하지 않으므로 switch 문으로 전개
    private static void EmitEnumHelper(
        StringBuilder sb,
        ParameterAnalysis param,
        string indent,
        string ownerToken)
    {
        var enumType = (INamedTypeSymbol)TypeClassifier.UnwrapNullable(param.Type);
        EmitEnumSwitchHelper(
            sb,
            enumType,
            indent,
            HelperName("__MapColumn_", ownerToken, param.Name),
            param.IsKey || param.IsForeignKey || param.IsBrandingValue);
    }

    private static void EmitEnumSwitchHelper(
        StringBuilder sb,
        INamedTypeSymbol enumType,
        string indent,
        string helperName,
        bool readsNumber)
    {
        var enumFullName = enumType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var enumNameLiteral = SymbolDisplay.FormatLiteral(enumType.ToDisplayString(), quote: true);

        sb.Append(indent).Append("private static ").Append(enumFullName).Append(' ')
            .Append(helperName).AppendLine("(string value, string column)");
        sb.Append(indent).AppendLine("{");
        sb.Append(indent).AppendLine("    switch (value)");
        sb.Append(indent).AppendLine("    {");

        foreach (var cellCase in BuildEnumCellCases(enumType))
        {
            sb.Append(indent).Append("        case \"").Append(cellCase.MemberName).AppendLine("\":");
            if (cellCase.NumericLabel is not null)
            {
                sb.Append(indent).Append("        case \"").Append(cellCase.NumericLabel).AppendLine("\":");
            }

            sb.Append(indent).Append("            return ").Append(enumFullName).Append('.').Append(cellCase.MemberName)
                .AppendLine(";");
        }

        sb.Append(indent).AppendLine("        default:");
        if (readsNumber)
        {
            var underlyingTypeName = enumType.EnumUnderlyingType!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            sb.Append(indent).Append("            if (!").Append(underlyingTypeName)
                .Append(".TryParse(value, global::System.Globalization.NumberStyles.AllowLeadingSign, ")
                .AppendLine("global::System.Globalization.CultureInfo.InvariantCulture, out var __number))");
            sb.Append(indent).AppendLine("            {");
            sb.Append(indent).Append("                throw global::Sdp.Csv.CsvMapperHelper.UndefinedEnumMemberOrInteger(value, ")
                .Append(enumNameLiteral).Append(", column, \"").Append(underlyingTypeName).AppendLine("\");");
            sb.Append(indent).AppendLine("            }");
            sb.AppendLine();
            sb.Append(indent).Append("            return (").Append(enumFullName).AppendLine(")__number;");
        }
        else
        {
            sb.Append(indent).Append("            throw global::Sdp.Csv.CsvMapperHelper.UndefinedEnumMember(value, ")
                .Append(enumNameLiteral).AppendLine(", column);");
        }

        sb.Append(indent).AppendLine("    }");
        sb.Append(indent).AppendLine("}");
    }

    // enum 셀이 글자 그대로 받는 표기다. 멤버마다 이름을 받고, 숫자 표기는 그 값을 가진 첫 멤버가 받는다.
    // string 외래 키가 enum 키를 찾을 때도 이 목록을 쓴다(FkTargetSetEmitter).
    internal static List<EnumCellCase> BuildEnumCellCases(INamedTypeSymbol enumType)
    {
        var members = enumType
            .GetMembers()
            .OfType<IFieldSymbol>()
            .Where(static f => f.IsConst)
            .ToList();

        var cases = new List<EnumCellCase>();
        var seenNumeric = new HashSet<string>();
        foreach (var member in members)
        {
            var numeric = EnumMemberNumericLiteral(member.ConstantValue);
            var isFirstWithValue = numeric is not null && seenNumeric.Add(numeric);
            cases.Add(new EnumCellCase(member.Name, isFirstWithValue ? numeric : null));
        }

        return cases;
    }

    private static string? EnumMemberNumericLiteral(object? constantValue)
    {
        // 컴파일 오류
        if (constantValue is null)
        {
            return null;
        }

        if (constantValue is ulong unsignedValue)
        {
            return unsignedValue.ToString(CultureInfo.InvariantCulture);
        }

        var value = Convert.ToInt64(constantValue, CultureInfo.InvariantCulture);

        return value.ToString(CultureInfo.InvariantCulture);
    }
}

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Sdp.SourceGenerator.Generators;

// DisplayBody 는 오류 메시지에 찍는 인스턴스 경로의 보간 문자열 본문이다(MonsterRecord[Id={__r.Id}].Drops[{__i1}]).
internal sealed record FkEmitContext(
    string SourceExpression,
    string InstanceVariable,
    string DisplayBody,
    bool DisplayHasInterpolation,
    int Depth)
{
    public static FkEmitContext Root(INamedTypeSymbol recordSymbol)
    {
        var keyClause = BuildKeyClause(recordSymbol, "__r");

        return new FkEmitContext(
            CsvSourceExpression.BuildFor(recordSymbol),
            "__r",
            recordSymbol.Name + keyClause,
            keyClause.Length > 0,
            Depth: 0);
    }

    public static string BuildKeyClause(INamedTypeSymbol record, string instanceVariable)
    {
        var keyParameter = KeyParameterResolver.Find(record);
        if (keyParameter is null)
        {
            return string.Empty;
        }

        var parts = KeyParameterResolver.FlattenKey(keyParameter, instanceVariable);
        var clauses = parts.Select(static part => part.Path + "={" + part.Access + FormatClause(part.Format) + "}");

        return "[" + string.Join(", ", clauses) + "]";
    }

    // 날짜와 시각 키는 선언한 형식으로 적어야 시트에 적힌 글자와 같아진다.
    // 이 글자는 생성 코드의 보간 문자열 안에 그대로 들어가므로 문자열 리터럴과 보간이 특별하게 읽는 글자를 이스케이프한다.
    private static string FormatClause(string? format)
    {
        if (format is null)
        {
            return string.Empty;
        }

        var escaped = format
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("{", "{{")
            .Replace("}", "}}");

        return ":" + escaped;
    }

    public FkEmitContext Enter(string parameterName, string instanceVariable)
    {
        return new FkEmitContext(
            SourceExpression,
            instanceVariable,
            DisplayBody + "." + parameterName,
            DisplayHasInterpolation,
            Depth + 1);
    }

    public FkEmitContext WithElement(string elementClause)
    {
        return this with
        {
            DisplayBody = DisplayBody + elementClause,
            DisplayHasInterpolation = DisplayHasInterpolation || elementClause.Length > 0,
        };
    }

    public string BuildDisplayExpression()
    {
        return DisplayHasInterpolation
            ? "global::System.FormattableString.Invariant($\"" + DisplayBody + "\")"
            : SymbolDisplay.FormatLiteral(DisplayBody, quote: true);
    }
}

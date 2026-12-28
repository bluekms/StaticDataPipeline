using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sdp.SourceGenerator.Generators;

internal static class NestedRecordParameterValidator
{
    public static HashSet<string> ValidateSingleValueRecordInnerValues(
        INamedTypeSymbol symbol,
        RecordDeclarationSyntax syntax,
        List<QualifiedParameter> allParameters,
        List<Diagnostic> diagnostics)
    {
        var rejected = new HashSet<string>();

        foreach (var qualified in allParameters)
        {
            var param = qualified.Parameter;
            var singleValueRecord = param.Nested ?? param.Collection?.ElementNested;
            if (singleValueRecord is not { IsTypeBrandingRecord: true })
            {
                continue;
            }

            var innerValue = singleValueRecord.Parameters[0];
            if (!innerValue.IsNullable)
            {
                continue;
            }

            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.SingleValueRecordInnerMustBeNonNullable,
                SymbolResolver.FindParameterLocation(symbol, syntax, qualified.Path),
                symbol.ToDisplayString(),
                qualified.Path,
                EmitHelper.DisplayNameWithoutNullable(singleValueRecord.Symbol),
                innerValue.Name));
            rejected.Add(qualified.Path);
        }

        return rejected;
    }

    // 스캐너의 RecordTypeChecker.CheckHasParameters 와 같은 기준이어야 한다. [Ignore] 파라미터는 세지 않는다.
    public static HashSet<string> ValidateNestedRecordParameters(
        INamedTypeSymbol symbol,
        RecordDeclarationSyntax syntax,
        List<QualifiedParameter> allParameters,
        List<Diagnostic> diagnostics)
    {
        var rejected = new HashSet<string>();

        foreach (var qualified in allParameters)
        {
            var param = qualified.Parameter;
            var nested = param.Nested ?? param.Collection?.ElementNested ?? param.Collection?.ValueNested;
            var recordWithoutParameters = FindRecordWithoutPrimaryConstructor(param.EffectiveType);
            if (nested is not null && nested.Parameters.All(static nestedParameter => nestedParameter.IsIgnored))
            {
                recordWithoutParameters = nested.Symbol;
            }

            if (recordWithoutParameters is null)
            {
                continue;
            }

            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.RecordParameterTypeHasNoParameters,
                SymbolResolver.FindParameterLocation(symbol, syntax, qualified.Path),
                symbol.ToDisplayString(),
                qualified.Path,
                EmitHelper.DisplayNameWithoutNullable(recordWithoutParameters)));
            rejected.Add(qualified.Path);
        }

        return rejected;
    }

    // record Slot; 처럼 괄호 없이 선언한 레코드는 기본 생성자가 없어 중첩 레코드로 분석되지 않는다.
    // 생성자는 구문으로 찾으므로 이 프로젝트에 선언한 레코드만 본다. 참조한 어셈블리의 레코드는 구문이 없다.
    private static INamedTypeSymbol? FindRecordWithoutPrimaryConstructor(ITypeSymbol type)
    {
        var unwrapped = TypeClassifier.UnwrapNullable(type);
        if (unwrapped is not INamedTypeSymbol { IsRecord: true } record)
        {
            return null;
        }

        if (record.DeclaringSyntaxReferences.Length == 0)
        {
            return null;
        }

        var primaryConstructor = SymbolResolver.FindPrimaryConstructor(record);
        if (primaryConstructor is not null)
        {
            return null;
        }

        return record;
    }
}

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sdp.SourceGenerator.Generators;

internal static class SymbolResolver
{
    public static bool IsGenericOrNestedInGeneric(INamedTypeSymbol symbol)
    {
        if (symbol.IsGenericType)
        {
            return true;
        }

        for (var type = symbol.ContainingType; type is not null; type = type.ContainingType)
        {
            if (type.IsGenericType)
            {
                return true;
            }
        }

        return false;
    }

    public static Diagnostic CreateGenericTargetDiagnostic(INamedTypeSymbol symbol, Location location)
    {
        return Diagnostic.Create(SdpDiagnostics.RecordCannotBeGeneric, location, symbol.ToDisplayString());
    }

    public static INamedTypeSymbol? FindStaticDataViewBase(INamedTypeSymbol symbol)
    {
        for (var type = symbol.BaseType; type is not null; type = type.BaseType)
        {
            if (type.ContainingNamespace?.ToDisplayString() == "Sdp.View" && type.Name == "StaticDataView")
            {
                return type;
            }
        }

        return null;
    }

    public static bool AreContainingTypesPartial(INamedTypeSymbol symbol)
    {
        return AreContainingTypesPartial(symbol, new List<Diagnostic>());
    }

    public static bool AreContainingTypesPartial(INamedTypeSymbol symbol, List<Diagnostic> diagnostics)
    {
        var allPartial = true;

        for (var parent = symbol.ContainingType; parent is not null; parent = parent.ContainingType)
        {
            var parentSyntax = parent.DeclaringSyntaxReferences
                .Select(static r => r.GetSyntax())
                .OfType<TypeDeclarationSyntax>()
                .FirstOrDefault();
            if (parentSyntax is null)
            {
                continue;
            }

            if (!parentSyntax.Modifiers.Any(static m => m.IsKind(SyntaxKind.PartialKeyword)))
            {
                allPartial = false;
                diagnostics.Add(Diagnostic.Create(
                    SdpDiagnostics.ContainingTypeMustBePartial,
                    parentSyntax.Identifier.GetLocation(),
                    parent.ToDisplayString()));
            }
        }

        return allPartial;
    }

    public static RecordDeclarationSyntax? FindRecordDeclaration(INamedTypeSymbol type)
    {
        return type.DeclaringSyntaxReferences
            .Select(static reference => reference.GetSyntax())
            .OfType<RecordDeclarationSyntax>()
            .FirstOrDefault();
    }

    // 'Position.Value' 도 이 레코드의 Position 에 둔다. 중첩 레코드의 선언에 두면 그 레코드를 쓰는 선언마다 같은 자리에 진단이 겹친다.
    public static Location FindParameterLocation(INamedTypeSymbol record, RecordDeclarationSyntax syntax, string path)
    {
        var separatorIndex = path.IndexOf('.');
        var parameterName = separatorIndex < 0 ? path : path.Substring(0, separatorIndex);
        var primaryConstructor = FindPrimaryConstructor(record);
        var parameter = primaryConstructor?.Parameters.FirstOrDefault(candidate => candidate.Name == parameterName);
        if (parameter is null)
        {
            return syntax.Identifier.GetLocation();
        }

        return parameter.Locations[0];
    }

    // 참조한 어셈블리의 enum 은 값을 적었는지 알 수 없으므로 소스에 선언한 enum 만 본다.
    public static IFieldSymbol? FindEnumMemberWithoutValue(ITypeSymbol type)
    {
        var enumType = TypeClassifier.UnwrapNullable(type);
        if (enumType.TypeKind != TypeKind.Enum)
        {
            return null;
        }

        foreach (var member in enumType.GetMembers().OfType<IFieldSymbol>())
        {
            var memberSyntax = member.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax();
            if (memberSyntax is EnumMemberDeclarationSyntax { EqualsValue: null })
            {
                return member;
            }
        }

        return null;
    }

    public static IMethodSymbol? FindPrimaryConstructor(INamedTypeSymbol type)
    {
        return type.InstanceConstructors
            .Where(static ctor => !ctor.IsImplicitlyDeclared)
            .FirstOrDefault(IsPrimaryConstructor);
    }

    private static bool IsPrimaryConstructor(IMethodSymbol constructor)
    {
        foreach (var reference in constructor.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax() is RecordDeclarationSyntax { ParameterList: not null })
            {
                return true;
            }
        }

        return false;
    }

    public static bool HasSingleTableSetConstructor(INamedTypeSymbol viewSymbol, INamedTypeSymbol tableSetType)
    {
        var declaredConstructors = viewSymbol.InstanceConstructors
            .Where(static ctor => !ctor.IsImplicitlyDeclared)
            .ToList();

        return declaredConstructors.Count == 1
            && declaredConstructors[0].Parameters.Length == 1
            && SymbolEqualityComparer.Default.Equals(declaredConstructors[0].Parameters[0].Type, tableSetType);
    }
}

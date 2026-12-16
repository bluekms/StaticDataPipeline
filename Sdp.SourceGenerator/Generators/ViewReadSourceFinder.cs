using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sdp.SourceGenerator.Generators;

internal static class ViewReadSourceFinder
{
    // TableSet 을 통째로 다른 타입에 넘겨 거기서 읽는 테이블은 찾지 못한다.
    public static ImmutableArray<TableFactoryPipeline.StaticDataRecordSource> Find(
        INamedTypeSymbol viewType,
        INamedTypeSymbol tableSetType,
        Compilation compilation,
        CancellationToken cancellationToken)
    {
        var tableProperties = tableSetType.GetMembers()
            .OfType<IPropertySymbol>()
            .ToList();
        var tablePropertyNames = new HashSet<string>(tableProperties.Select(static property => property.Name));

        var declarations = new List<ClassDeclarationSyntax>();
        for (var type = viewType; type is not null; type = type.BaseType)
        {
            var typeDeclarations = type.DeclaringSyntaxReferences
                .Select(reference => reference.GetSyntax(cancellationToken))
                .OfType<ClassDeclarationSyntax>();
            declarations.AddRange(typeDeclarations);
        }

        var readProperties = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var declaration in declarations)
        {
            var semanticModel = compilation.GetSemanticModel(declaration.SyntaxTree);
            var candidates = declaration.DescendantNodes()
                .OfType<IdentifierNameSyntax>()
                .Where(name => tablePropertyNames.Contains(name.Identifier.ValueText));
            foreach (var candidate in candidates)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var symbol = semanticModel.GetSymbolInfo(candidate, cancellationToken).Symbol;
                if (symbol is IPropertySymbol && SymbolEqualityComparer.Default.Equals(symbol.ContainingType, tableSetType))
                {
                    readProperties.Add(symbol);
                }
            }
        }

        var sources = ImmutableArray.CreateBuilder<TableFactoryPipeline.StaticDataRecordSource>();
        foreach (var property in tableProperties.Where(readProperties.Contains))
        {
            var source = FindRecordSource(property);
            if (source is not null && !sources.Contains(source))
            {
                sources.Add(source);
            }
        }

        return sources.ToImmutable();
    }

    private static TableFactoryPipeline.StaticDataRecordSource? FindRecordSource(IPropertySymbol tableProperty)
    {
        if (tableProperty.Type is not INamedTypeSymbol tableType)
        {
            return null;
        }

        var tableBase = TableFactoryPipeline.FindStaticDataTableBase(tableType);
        if (tableBase is null || tableBase.TypeArguments[0] is not INamedTypeSymbol recordType)
        {
            return null;
        }

        return TableFactoryPipeline.ExtractStaticDataRecordAttribute(recordType);
    }
}

using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Resources;

namespace SchemaInfoScanner.Collectors;

public sealed class ParameterNamedTypeSymbolCollector(SemanticModel semanticModel)
{
    private readonly Dictionary<ParameterName, INamedTypeSymbol> namedTypeSymbolDictionary = [];

    public int Count => namedTypeSymbolDictionary.Count;

    public IEnumerable<ParameterName> ParameterNames => namedTypeSymbolDictionary.Keys;

    public INamedTypeSymbol this[ParameterName parameterName] => namedTypeSymbolDictionary[parameterName];

    public void Collect(RecordName recordName, ParameterSyntax parameter)
    {
        if (parameter.Type is null)
        {
            throw new NotSupportedException();
        }

        var recordParameterName = new ParameterName(recordName, parameter);
        var parameterSymbol = semanticModel.GetDeclaredSymbol(parameter);
        if (parameterSymbol?.Type is not INamedTypeSymbol namedTypeSymbol)
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.NotSupportedParameterType,
                recordParameterName.Name,
                parameter.Type.ToString(),
                recordName.FullName));
        }

        namedTypeSymbolDictionary.Add(recordParameterName, namedTypeSymbol);
    }
}

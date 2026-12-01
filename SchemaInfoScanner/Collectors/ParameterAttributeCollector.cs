using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Schemata;

namespace SchemaInfoScanner.Collectors;

public sealed class ParameterAttributeCollector
{
    private readonly Dictionary<ParameterName, IReadOnlyList<AttributeInfo>> attributesDictionary = [];

    public int Count => attributesDictionary.Count;

    public bool ContainsRecord(ParameterName parameterName)
    {
        return attributesDictionary.ContainsKey(parameterName);
    }

    public IReadOnlyList<AttributeInfo> this[ParameterName parameterName] => attributesDictionary[parameterName];

    public void Collect(RecordName recordName, ParameterSyntax parameter, SemanticModel semanticModel)
    {
        var recordParameterName = new ParameterName(recordName, parameter);
        var attributeList = AttributeInfoReader.Read(parameter.AttributeLists, semanticModel);

        attributesDictionary.Add(recordParameterName, attributeList);
    }
}

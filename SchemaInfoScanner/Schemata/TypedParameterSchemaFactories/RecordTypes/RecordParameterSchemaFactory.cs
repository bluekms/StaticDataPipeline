using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SchemaInfoScanner.Collectors;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;
using SchemaInfoScanner.TypeCheckers;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemaFactories.RecordTypes;

public static class RecordParameterSchemaFactory
{
    public static ParameterSchemaBase Create(
        ParameterName parameterName,
        INamedTypeSymbol parameterSymbol,
        IReadOnlyList<AttributeInfo> attributeList,
        INamedTypeSymbol parentRecordSymbol,
        SchemaFactoryContext context,
        bool allowsNull = false)
    {
        // 컬렉션 원소처럼 TypedParameterSchemaFactory 의 같은 검사를 거치지 않고 오는 경로가 있다.
        if (TypedParameterSchemaFactory.IsDeclaredOutsideRecordSources(parameterSymbol))
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.TypeNotDeclaredInRecordSources,
                parameterName.Name,
                parameterSymbol.ToDisplayString(),
                parameterName.RecordName.FullName));
        }

        if (!RecordTypeChecker.IsSupportedRecordType(parameterSymbol))
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.FactoryNotSupportedRecordType,
                parameterName.Name,
                parameterSymbol.DisplayName(),
                parameterName.RecordName.FullName));
        }

        var isFirstVisit = context.VisitingRecords.Add(parameterSymbol);
        if (!isFirstVisit)
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.CircularReference,
                new RecordName(parameterSymbol).FullName));
        }

        try
        {
            var parameterSchemata = CreateMemberSchemata(parameterSymbol, context);

            return new RecordParameterSchema(parameterName, parameterSymbol, attributeList, parameterSchemata, allowsNull);
        }
        finally
        {
            context.VisitingRecords.Remove(parameterSymbol);
        }
    }

    private static List<ParameterSchemaBase> CreateMemberSchemata(
        INamedTypeSymbol recordSymbol,
        SchemaFactoryContext context)
    {
        var recordName = new RecordName(recordSymbol);
        var memberProperties = recordSymbol
            .GetMembers()
            .OfType<IPropertySymbol>()
            .Where(x => x.DeclaringSyntaxReferences.Length > 0)
            .Where(x => !string.IsNullOrEmpty(x.Name))
            .Where(x => x.Type is INamedTypeSymbol);

        var parameterSchemata = new List<ParameterSchemaBase>();
        foreach (var member in memberProperties)
        {
            var syntax = member.DeclaringSyntaxReferences[0].GetSyntax();
            var memberAttributeList = ReadMemberAttributes(syntax, context.SemanticModel);
            if (AttributeAccessors.HasAttribute<IgnoreAttribute>(memberAttributeList))
            {
                continue;
            }

            var parameterName = new ParameterName(recordName, member.Name, IsNullableTypeSyntax(syntax));
            var innerSchema = TypedParameterSchemaFactory.Create(
                parameterName,
                (INamedTypeSymbol)member.Type,
                memberAttributeList,
                recordSymbol,
                context);

            parameterSchemata.Add(innerSchema);
        }

        return parameterSchemata;
    }

    private static IReadOnlyList<AttributeInfo> ReadMemberAttributes(SyntaxNode syntax, SemanticModel semanticModel)
    {
        return syntax switch
        {
            ParameterSyntax parameter => AttributeInfoReader.Read(parameter.AttributeLists, semanticModel),
            PropertyDeclarationSyntax property => AttributeInfoReader.Read(property.AttributeLists, semanticModel),
            _ => [],
        };
    }

    private static bool IsNullableTypeSyntax(SyntaxNode syntax)
    {
        return syntax switch
        {
            ParameterSyntax parameter => parameter.Type is NullableTypeSyntax,
            PropertyDeclarationSyntax property => property.Type is NullableTypeSyntax,
            _ => false,
        };
    }
}

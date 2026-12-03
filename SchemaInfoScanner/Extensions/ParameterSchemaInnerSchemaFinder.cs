using System.Globalization;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.TypeCheckers;

namespace SchemaInfoScanner.Extensions;

public static class ParameterSchemaInnerSchemaFinder
{
    public static RecordSchema FindInnerRecordSchema(
        this ParameterSchemaBase parameter,
        RecordSchemaCatalog recordSchemaCatalog)
    {
        var typeArgument = GetTypeArgument(parameter);
        var typeArgumentSchema = recordSchemaCatalog.TryFind(typeArgument);
        if (typeArgumentSchema is null)
        {
            var innerException = new KeyNotFoundException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.RecordSchemaNotFound,
                typeArgument.DisplayName()));
            var msg = string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.NotSupportedParameterType,
                parameter.ParameterName.Name,
                parameter.NamedTypeSymbol.DisplayName(),
                parameter.ParameterName.RecordName.FullName);
            throw new NotSupportedException(msg, innerException);
        }

        return typeArgumentSchema;
    }

    private static INamedTypeSymbol GetTypeArgument(ParameterSchemaBase parameter)
    {
        if (ArrayTypeChecker.IsSupportedArrayType(parameter.NamedTypeSymbol) ||
            SetTypeChecker.IsSupportedSetType(parameter.NamedTypeSymbol))
        {
            var elementSymbol = (INamedTypeSymbol)parameter.NamedTypeSymbol.TypeArguments.Single();

            return RecordTypeChecker.UnwrapNullable(elementSymbol);
        }
        else if (MapTypeChecker.IsSupportedMapType(parameter.NamedTypeSymbol))
        {
            return (INamedTypeSymbol)parameter.NamedTypeSymbol.TypeArguments.Last();
        }

        throw new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.ExpectedRecordCollectionType,
            parameter.ParameterName.FullName));
    }
}

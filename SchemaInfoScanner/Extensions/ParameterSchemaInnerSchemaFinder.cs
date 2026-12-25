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
        var elementSymbol = (INamedTypeSymbol)parameter.NamedTypeSymbol.TypeArguments.Single();
        var typeArgument = RecordTypeChecker.UnwrapNullable(elementSymbol);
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
}

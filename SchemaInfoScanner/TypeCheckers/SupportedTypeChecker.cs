using System.Globalization;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Exceptions;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.SchemaValidators;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;

namespace SchemaInfoScanner.TypeCheckers;

internal static class SupportedTypeChecker
{
    public static void Check(
        ParameterSchemaBase parameter,
        RecordSchemaCatalog recordSchemaCatalog,
        HashSet<RecordName> visited,
        ILogger logger)
    {
        LogTrace(logger, parameter.ParameterName.FullName, null);

        var validator = new SchemaRuleValidator();
        var validateResult = validator.Validate(parameter);
        if (!validateResult.IsValid)
        {
            var violations = validateResult.Errors
                .Select(e => e.ErrorMessage)
                .ToList();

            throw new InvalidAttributeUsageException(violations);
        }

        if (PrimitiveTypeChecker.IsSupportedPrimitiveType(parameter.NamedTypeSymbol))
        {
            PrimitiveTypeChecker.Check(parameter);

            return;
        }

        if (CollectionTypeChecker.IsSupportedCollectionType(parameter.NamedTypeSymbol))
        {
            CheckSupportedCollectionType(parameter, recordSchemaCatalog, visited, logger);

            return;
        }

        var recordSchema = recordSchemaCatalog.TryFind(parameter.NamedTypeSymbol);
        if (recordSchema is null)
        {
            var innerException = new KeyNotFoundException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.RecordSchemaNotFound,
                parameter.NamedTypeSymbol.DisplayName()));

            var msg = string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.NotSupportedParameterType,
                parameter.ParameterName.Name,
                parameter.NamedTypeSymbol.DisplayName(),
                parameter.ParameterName.RecordName.FullName);
            throw new NotSupportedException(msg, innerException);
        }

        RecordTypeChecker.CheckHasParameters(parameter, recordSchema);

        var isDeclaredNullable = parameter.ParameterName.IsNullableTypeSyntax ||
                                 parameter is RecordParameterSchema { AllowsNull: true };
        if (isDeclaredNullable)
        {
            NullableSingleValueRecordChecker.CheckDirect(parameter);
        }

        SingleValueRecordChecker.CheckDirect(parameter);
        RecordTypeChecker.Check(recordSchema, recordSchemaCatalog, visited, logger);
    }

    private static void CheckSupportedCollectionType(
        ParameterSchemaBase parameter,
        RecordSchemaCatalog recordSchemaCatalog,
        HashSet<RecordName> visited,
        ILogger logger)
    {
        if (SetTypeChecker.IsSupportedSetType(parameter.NamedTypeSymbol))
        {
            SetTypeChecker.Check(parameter, recordSchemaCatalog, visited, logger);
        }
        else if (ArrayTypeChecker.IsSupportedArrayType(parameter.NamedTypeSymbol))
        {
            ArrayTypeChecker.Check(parameter, recordSchemaCatalog, visited, logger);
        }
        else if (MapTypeChecker.IsSupportedMapType(parameter.NamedTypeSymbol))
        {
            MapTypeChecker.Check(parameter, recordSchemaCatalog, visited, logger);
        }
        else
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.NotSupportedCollectionType,
                parameter.ParameterName.Name,
                parameter.ParameterName.RecordName.FullName));
        }
    }

    private static readonly Action<ILogger, string, Exception?> LogTrace =
        LoggerMessage.Define<string>(LogLevel.Trace, new EventId(0), "{Message}");
}

using System.Globalization;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.AttributeCheckers;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;

internal static class MapCompatibilityChecker
{
    public static void Check(
        CompatibilityContext context,
        ParameterName parameterName,
        string columnName,
        int length,
        RecordTypeGenericArgumentSchema valueSchema)
    {
        if (valueSchema.NestedSchema is not RecordParameterSchema valueRecordSchema)
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.ValueTypeMustBeRecordParameterSchema,
                parameterName));
        }

        var keyParameters = valueRecordSchema.ParameterSchemata
            .Where(m => m.HasAttribute<KeyAttribute>())
            .ToList();
        if (keyParameters.Count != 1)
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.ValueRecordMustHaveOneKeyParameter,
                parameterName));
        }

        var keyParameterSchema = keyParameters[0];
        var startPosition = context.Position;
        var keyContext = CompatibilityContext.CreateCollectKey(context.MetadataCatalogs, context.Cells, startPosition, context.PathPrefix, context.Errors);

        for (var i = 0; i < length; i++)
        {
            var previousPath = keyContext.EnterPath(FormattableString.Invariant($"{columnName}[{i}]."));
            var errorCount = keyContext.Errors?.Count ?? 0;
            foreach (var parameterSchema in valueRecordSchema.ParameterSchemata)
            {
                if (parameterSchema == keyParameterSchema)
                {
                    keyContext.BeginKeyScope();
                    parameterSchema.CheckCompatibilityOrCollect(keyContext);
                    keyContext.EndKeyScope();
                }
                else
                {
                    parameterSchema.CheckCompatibilityOrCollect(keyContext);
                }
            }

            // 읽지 못한 셀이 있으면 두 컬럼을 견주지 않는다.
            if (keyContext.Errors is null || keyContext.Errors.Count == errorCount)
            {
                ColumnComparisonChecker.Check(valueRecordSchema.ParameterSchemata, keyContext);
            }

            keyContext.RestorePath(previousPath);
        }

        keyContext.ValidateNoDuplicates();
        context.Skip(keyContext.Position - startPosition);
    }
}

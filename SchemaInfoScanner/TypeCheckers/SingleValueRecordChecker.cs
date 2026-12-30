using System.Globalization;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;

namespace SchemaInfoScanner.TypeCheckers;

internal static class SingleValueRecordChecker
{
    public static void CheckDirect(ParameterSchemaBase parameter)
    {
        if (parameter is RecordParameterSchema recordParameter)
        {
            CheckInnerValue(parameter, recordParameter);
        }
    }

    public static void CheckElement(ParameterSchemaBase parameter)
    {
        var elementSchema = NullableSingleValueRecordChecker.FindElementSchema(parameter);
        if (elementSchema is not null)
        {
            CheckInnerValue(parameter, elementSchema);
        }
    }

    public static bool IsElement(ParameterSchemaBase parameter)
    {
        var elementSchema = NullableSingleValueRecordChecker.FindElementSchema(parameter);

        return elementSchema is not null && elementSchema.IsSingleValueRecord();
    }

    private static void CheckInnerValue(ParameterSchemaBase parameter, RecordParameterSchema recordParameter)
    {
        if (!recordParameter.IsSingleValueRecord())
        {
            return;
        }

        var innerValue = recordParameter.ParameterSchemata[0];
        if (innerValue.IsNullable())
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.SingleValueRecordInnerMustBeNonNullable,
                parameter.ParameterName.Name,
                innerValue.ParameterName.Name,
                parameter.ParameterName.RecordName.FullName,
                innerValue.ParameterName.RecordName.FullName));
        }
    }
}

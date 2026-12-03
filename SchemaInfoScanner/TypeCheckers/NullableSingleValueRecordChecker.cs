using System.Globalization;
using System.Text;
using SchemaInfoScanner.Exceptions;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;
using Sdp.Attributes;

namespace SchemaInfoScanner.TypeCheckers;

// 소스 제너레이터의 ParameterEmittability.IsNullableBrandingEmittable 과 같은 규칙이어야 한다.
internal static class NullableSingleValueRecordChecker
{
    public static void CheckDirect(ParameterSchemaBase parameter)
    {
        if (parameter is not RecordParameterSchema recordParameter || !recordParameter.IsNullable())
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.NullableRecordNotSupported,
                parameter.ParameterName.Name,
                parameter.ParameterName.RecordName.FullName));
        }
    }

    public static void CheckElement(ParameterSchemaBase parameter, CompositeFormat notSupportedMessage)
    {
        var elementSchema = FindElementSchema(parameter);
        if (elementSchema is null || !elementSchema.IsNullable())
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                notSupportedMessage,
                parameter.ParameterName.Name,
                parameter.ParameterName.RecordName.FullName));
        }

        if (!parameter.HasAttribute<NullStringAttribute>())
        {
            throw new InvalidAttributeUsageException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.NullStringAttributeRequiredForNullable,
                parameter.ParameterName.Name,
                parameter.ParameterName.RecordName.FullName));
        }
    }

    public static RecordParameterSchema? FindElementSchema(ParameterSchemaBase parameter)
    {
        var genericArgumentSchema = parameter switch
        {
            RecordArrayParameterSchema array => array.GenericArgumentSchema,
            RecordSetParameterSchema set => set.GenericArgumentSchema,
            _ => null,
        };

        return genericArgumentSchema?.NestedSchema as RecordParameterSchema;
    }
}

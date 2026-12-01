using System.Globalization;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Resources;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.AttributeCheckers;

public static class NullStringAttributeChecker
{
    public sealed record Result(bool IsNull);

    public static Result Check(ParameterSchemaBase parameterSchema, string argument)
    {
        if (!parameterSchema.TryGetAttributeValue<NullStringAttribute, string>(0, out var attributeValue))
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.NullStringAttributeNotFound,
                parameterSchema.ParameterName.FullName));
        }

        return new(argument == attributeValue);
    }
}

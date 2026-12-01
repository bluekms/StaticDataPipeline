using System.Diagnostics.CodeAnalysis;
using SchemaInfoScanner.Schemata;

namespace SchemaInfoScanner.Extensions;

public static class ParameterSchemaBaseAttributeAccessors
{
    public static bool HasAttribute<T>(this ParameterSchemaBase parameterSchema)
        where T : Attribute
    {
        return AttributeAccessors.HasAttribute<T>(parameterSchema.AttributeList);
    }

    public static TValue GetAttributeValue<TAttribute, TValue>(
        this ParameterSchemaBase parameterSchema,
        int attributeParameterIndex = 0)
        where TAttribute : Attribute
    {
        return AttributeAccessors.GetAttributeValue<TAttribute, TValue>(parameterSchema.AttributeList, attributeParameterIndex);
    }

    public static bool TryGetAttributeValue<TAttribute, TValue>(
        this ParameterSchemaBase parameterSchema,
        int attributeParameterIndex,
        [NotNullWhen(true)] out TValue? value)
        where TAttribute : Attribute
    {
        var found = AttributeAccessors.TryGetAttributeValue<TAttribute, TValue>(
            parameterSchema.AttributeList,
            out var result,
            attributeParameterIndex);
        value = found ? result : default;

        return found;
    }

    public static IReadOnlyList<string> GetAttributeValueList<TAttribute>(this ParameterSchemaBase parameterSchema)
        where TAttribute : Attribute
    {
        return AttributeAccessors.GetAttributeValueList<TAttribute>(parameterSchema.AttributeList);
    }
}

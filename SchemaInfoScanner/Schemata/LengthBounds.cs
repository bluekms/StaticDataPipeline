using SchemaInfoScanner.Extensions;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata;

public sealed record LengthBounds(int Minimum, int Maximum)
{
    public bool IsExact()
    {
        return Minimum == Maximum;
    }

    // [Length(n)] 은 인자가 하나라 최소와 최대가 모두 n 이다.
    public static LengthBounds? Find(IReadOnlyList<AttributeInfo> attributes)
    {
        if (!AttributeAccessors.HasAttribute<LengthAttribute>(attributes))
        {
            return null;
        }

        var attributeName = AttributeAccessors.AttributeName<LengthAttribute>();
        var attribute = attributes.Single(x => x.Name == attributeName);
        var first = AttributeAccessors.GetAttributeValue<LengthAttribute, int>(attributes, 0);
        if (attribute.Arguments.Count < 2)
        {
            return new(first, first);
        }

        var second = AttributeAccessors.GetAttributeValue<LengthAttribute, int>(attributes, 1);

        return new(first, second);
    }
}

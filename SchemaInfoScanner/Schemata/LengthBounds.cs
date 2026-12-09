using SchemaInfoScanner.Extensions;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata;

public sealed record LengthBounds(int Minimum, int Maximum)
{
    private const string MinimumArgumentName = "minimumLength";
    private const string MaximumArgumentName = "maximumLength";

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
        if (attribute.Arguments.Count < 2)
        {
            var length = AttributeAccessors.GetAttributeValue<LengthAttribute, int>(attributes, 0);

            return new(length, length);
        }

        var minimumIndex = ArgumentIndexOf(attribute, MinimumArgumentName, 0);
        var maximumIndex = ArgumentIndexOf(attribute, MaximumArgumentName, 1);
        var minimum = AttributeAccessors.GetAttributeValue<LengthAttribute, int>(attributes, minimumIndex);
        var maximum = AttributeAccessors.GetAttributeValue<LengthAttribute, int>(attributes, maximumIndex);

        return new(minimum, maximum);
    }

    // 이름을 붙인 인자는 적은 순서가 생성자의 파라미터 순서와 다를 수 있다.
    private static int ArgumentIndexOf(AttributeInfo attribute, string argumentName, int positionalIndex)
    {
        for (var i = 0; i < attribute.Arguments.Count; i++)
        {
            if (attribute.Arguments[i].ArgumentName == argumentName)
            {
                return i;
            }
        }

        return positionalIndex;
    }
}

using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Sdp.SourceGenerator.Generators;

internal static class KeyParameterResolver
{
    public static IParameterSymbol? Find(INamedTypeSymbol record)
    {
        var primaryConstructor = SymbolResolver.FindPrimaryConstructor(record);
        if (primaryConstructor is null)
        {
            return null;
        }

        foreach (var param in primaryConstructor.Parameters)
        {
            foreach (var attr in param.GetAttributes())
            {
                if (attr.AttributeClass?.Name == SdpAttributeNames.Key && SdpAttributeNames.IsSdpAttribute(attr))
                {
                    return param;
                }
            }
        }

        return null;
    }

    public static List<ValuePart> FlattenKey(IParameterSymbol keyParameter, string instanceVariable)
    {
        var access = instanceVariable + "." + EmitHelper.EscapeIdentifier(keyParameter.Name);

        return Flatten(
            keyParameter.Type,
            ColumnNameOf(keyParameter),
            access,
            FormatOf(keyParameter),
            includeCollections: false);
    }

    // record 의 ToString() 은 "ItemId { Value = 3 }" 꼴이라 오류 문구에 그대로 적지 않는다.
    // 강타입 래퍼는 안쪽 값 하나로, 중첩 레코드는 파라미터마다 하나씩 CSV 컬럼 경로와 함께 푼다.
    public static List<ValuePart> Flatten(
        ITypeSymbol type,
        string path,
        string access,
        string? format,
        bool includeCollections)
    {
        var parts = new List<ValuePart>();
        var visiting = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        AddParts(parts, visiting, type, path, access, format, includeCollections);

        return parts;
    }

    public static string ValueArrayExpression(List<ValuePart> parts)
    {
        var values = parts.Select(ValueExpression);

        return "new string[] { " + string.Join(", ", values) + " }";
    }

    // 날짜와 시각은 선언한 형식으로 적어야 CSV 에 적힌 글자와 같아진다.
    private static string ValueExpression(ValuePart part)
    {
        if (part.IsText)
        {
            return part.Access;
        }

        if (part.Format is null)
        {
            return "global::System.FormattableString.Invariant($\"{" + part.Access + "}\")";
        }

        var escapedFormat = part.Format.Replace("{", "{{").Replace("}", "}}");
        var compositeFormat = SymbolDisplay.FormatLiteral("{0:" + escapedFormat + "}", quote: true);

        return "string.Format(global::System.Globalization.CultureInfo.InvariantCulture, " + compositeFormat + ", " + part.Access + ")";
    }

    private static void AddParts(
        List<ValuePart> parts,
        HashSet<ITypeSymbol> visiting,
        ITypeSymbol type,
        string path,
        string access,
        string? format,
        bool includeCollections)
    {
        var memberSeparator = TypeClassifier.IsNullable(type) ? "?." : ".";
        var unwrapped = TypeClassifier.UnwrapNullable(type);
        var valueDisplayMember = FkTargetResolver.ResolveValueDisplayMember(unwrapped);
        if (valueDisplayMember is not null)
        {
            parts.Add(new ValuePart(path, access + memberSeparator + EmitHelper.EscapeIdentifier(valueDisplayMember), format));

            return;
        }

        var nestedParameters = NestedRecordParameters(unwrapped, includeCollections);
        if (nestedParameters.Count == 0)
        {
            parts.Add(new ValuePart(path, access, format));

            return;
        }

        // 자기 자신을 파라미터로 갖는 레코드는 끝없이 풀리므로 풀고 있는 타입을 다시 만나면 풀지 않는다.
        var isAlreadyVisiting = !visiting.Add(unwrapped);
        if (isAlreadyVisiting)
        {
            parts.Add(new ValuePart(path, access, format));

            return;
        }

        foreach (var parameter in nestedParameters)
        {
            var columnName = ColumnNameOf(parameter);
            var childPath = path.Length == 0 ? columnName : path + "." + columnName;
            var childAccess = access + memberSeparator + EmitHelper.EscapeIdentifier(parameter.Name);
            var collection = TypeClassifier.ClassifyCollection(TypeClassifier.UnwrapNullable(parameter.Type));
            if (collection is not null)
            {
                var collectionText = CollectionText(visiting, collection, childAccess, FormatOf(parameter));
                parts.Add(new ValuePart(childPath, collectionText, Format: null, IsText: true));

                continue;
            }

            AddParts(parts, visiting, parameter.Type, childPath, childAccess, FormatOf(parameter), includeCollections);
        }

        visiting.Remove(unwrapped);
    }

    // 컬렉션은 "[1, 2]" 처럼 대괄호로 묶은 글자 하나로 적는다. 원소가 값이 여럿인 레코드이면 "[(1, a), (2, b)]" 처럼 소괄호로 묶는다.
    private static string CollectionText(
        HashSet<ITypeSymbol> visiting,
        CollectionInfo collection,
        string access,
        string? format)
    {
        // 풀고 있는 레코드가 늘 때마다 이름이 달라져 겹친 람다의 파라미터가 서로 가리지 않는다.
        var element = "__c" + visiting.Count.ToString(CultureInfo.InvariantCulture);
        var elementParts = new List<ValuePart>();
        AddParts(elementParts, visiting, collection.ElementType, string.Empty, element, format, includeCollections: true);

        var elementTexts = elementParts
            .Select(ValueExpression)
            .ToList();
        var elementText = elementTexts[0];
        if (elementTexts.Count > 1)
        {
            elementText = "\"(\" + string.Join(\", \", new string[] { " + string.Join(", ", elementTexts) + " }) + \")\"";
        }

        // Dictionary 의 값 레코드에는 키도 들어 있어 값만 적는다.
        var elements = collection.Kind == CollectionKind.FrozenDictionary ? access + ".Values" : access;

        return "\"[\" + string.Join(\", \", global::System.Linq.Enumerable.Select(" + elements + ", " + element + " => " + elementText + ")) + \"]\"";
    }

    private static string ColumnNameOf(IParameterSymbol parameter)
    {
        return FirstStringArgument(parameter, SdpAttributeNames.ColumnName) ?? parameter.Name;
    }

    private static string? FormatOf(IParameterSymbol parameter)
    {
        return FirstStringArgument(parameter, SdpAttributeNames.DateTimeFormat)
            ?? FirstStringArgument(parameter, SdpAttributeNames.TimeSpanFormat);
    }

    private static string? FirstStringArgument(IParameterSymbol parameter, string attributeName)
    {
        var attribute = parameter.GetAttributes()
            .Where(candidate => candidate.AttributeClass?.Name == attributeName)
            .FirstOrDefault(SdpAttributeNames.IsSdpAttribute);
        if (attribute is null || attribute.ConstructorArguments.Length == 0)
        {
            return null;
        }

        return attribute.ConstructorArguments[0].Value as string;
    }

    private static List<IParameterSymbol> NestedRecordParameters(ITypeSymbol type, bool includeCollections)
    {
        if (type is not INamedTypeSymbol { IsRecord: true } namedType)
        {
            return [];
        }

        if (TypeClassifier.ClassifyScalar(type) != ScalarKind.Unsupported)
        {
            return [];
        }

        var primaryConstructor = SymbolResolver.FindPrimaryConstructor(namedType);
        if (primaryConstructor is null)
        {
            return [];
        }

        return primaryConstructor.Parameters
            .Where(static parameter => !parameter.GetAttributes()
                .Where(static attribute => attribute.AttributeClass?.Name == SdpAttributeNames.Ignore)
                .Any(SdpAttributeNames.IsSdpAttribute))
            .Where(parameter => includeCollections
                || TypeClassifier.ClassifyCollection(TypeClassifier.UnwrapNullable(parameter.Type)) is null)
            .ToList();
    }
}

// 강타입 래퍼의 CSV 헤더는 Id 와 Id.Value 를 모두 받으므로 Path 에는 짧은 쪽(Id)을 적는다.
// IsText 이면 Access 는 이미 문구에 적을 글자를 만드는 식이다.
internal sealed record ValuePart(string Path, string Access, string? Format, bool IsText = false);

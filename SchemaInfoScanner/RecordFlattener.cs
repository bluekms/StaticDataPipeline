using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.TypeCheckers;
using Sdp.Attributes;

namespace SchemaInfoScanner;

public static class RecordFlattener
{
    public sealed record FlattenedHeader(string Name, string? DateTimeFormat, string? ExpandedName = null);

    private enum ElementHeaderShape
    {
        Scalar,
        SingleValueRecord,
        Record,
    }

    public static IReadOnlyList<string> Flatten(
        RecordSchema recordSchema,
        RecordSchemaCatalog recordSchemaCatalog,
        ILogger logger,
        IReadOnlyList<string>? sheetHeaders = null)
    {
        return FlattenHeaders(recordSchema, recordSchemaCatalog, logger, sheetHeaders)
            .Select(x => x.Name)
            .ToList();
    }

    public static IReadOnlyList<FlattenedHeader> FlattenHeaders(
        RecordSchema recordSchema,
        RecordSchemaCatalog recordSchemaCatalog,
        ILogger logger,
        IReadOnlyList<string>? sheetHeaders = null)
    {
        return OnFlatten(
            recordSchema,
            recordSchemaCatalog,
            string.Empty,
            logger,
            sheetHeaders);
    }

    private static List<FlattenedHeader> OnFlatten(
        RecordSchema recordSchema,
        RecordSchemaCatalog recordSchemaCatalog,
        string parentPrefix,
        ILogger logger,
        IReadOnlyList<string>? sheetHeaders)
    {
        var headers = new List<FlattenedHeader>();

        foreach (var parameter in recordSchema.ParameterSchemata)
        {
            var name = HeaderNameOf(parameter);

            var headerName = string.IsNullOrEmpty(parentPrefix)
                ? name
                : $"{parentPrefix}.{name}";

            var dateTimeFormat = FindDateTimeFormat(parameter);
            if (PrimitiveTypeChecker.IsSupportedPrimitiveType(parameter.NamedTypeSymbol))
            {
                headers.Add(new(headerName, dateTimeFormat));
            }
            else if (CollectionTypeChecker.IsPrimitiveCollection(parameter.NamedTypeSymbol))
            {
                if (parameter.HasAttribute<SingleColumnCollectionAttribute>())
                {
                    headers.Add(new(headerName, dateTimeFormat));
                }
                else
                {
                    var length = ResolveLength(parameter, headerName, sheetHeaders, ElementHeaderShape.Scalar);

                    for (var i = 0; i < length; ++i)
                    {
                        headers.Add(new(FormattableString.Invariant($"{headerName}[{i}]"), dateTimeFormat));
                    }
                }
            }
            else if (MapTypeChecker.IsSupportedMapType(parameter.NamedTypeSymbol))
            {
                var typeArgument = (INamedTypeSymbol)parameter.NamedTypeSymbol.TypeArguments.Last();
                var innerRecordSchema = recordSchemaCatalog.Find(typeArgument);

                if (IsSingleValueRecord(innerRecordSchema))
                {
                    AddSingleValueElementHeaders(headers, parameter, headerName, innerRecordSchema, sheetHeaders);
                }
                else
                {
                    var length = ResolveLength(parameter, headerName, sheetHeaders, ElementHeaderShape.Record);

                    for (var i = 0; i < length; ++i)
                    {
                        var innerFlattenResult = OnFlatten(
                            innerRecordSchema,
                            recordSchemaCatalog,
                            $"{headerName}[{i}]",
                            logger,
                            sheetHeaders);

                        headers.AddRange(innerFlattenResult);
                    }
                }
            }
            else if (CollectionTypeChecker.IsSupportedCollectionType(parameter.NamedTypeSymbol))
            {
                var typeArgument = (INamedTypeSymbol)parameter.NamedTypeSymbol.TypeArguments.Single();
                var innerRecordSchema = recordSchemaCatalog.Find(RecordTypeChecker.UnwrapNullable(typeArgument));

                if (IsSingleValueRecord(innerRecordSchema))
                {
                    AddSingleValueElementHeaders(headers, parameter, headerName, innerRecordSchema, sheetHeaders);
                }
                else
                {
                    var length = ResolveLength(parameter, headerName, sheetHeaders, ElementHeaderShape.Record);

                    for (var i = 0; i < length; ++i)
                    {
                        var innerFlattenResult = OnFlatten(
                            innerRecordSchema,
                            recordSchemaCatalog,
                            $"{headerName}[{i}]",
                            logger,
                            sheetHeaders);

                        headers.AddRange(innerFlattenResult);
                    }
                }
            }
            else
            {
                var innerRecordSchema = recordSchemaCatalog.Find(parameter.NamedTypeSymbol);

                if (IsSingleValueRecord(innerRecordSchema))
                {
                    var innerParameter = innerRecordSchema.ParameterSchemata[0];
                    headers.Add(new(headerName, FindDateTimeFormat(innerParameter), $"{headerName}.{HeaderNameOf(innerParameter)}"));
                }
                else
                {
                    var innerFlatten = OnFlatten(
                        innerRecordSchema,
                        recordSchemaCatalog,
                        headerName,
                        logger,
                        sheetHeaders);

                    headers.AddRange(innerFlatten);
                }
            }
        }

        return headers;
    }

    private static void AddSingleValueElementHeaders(
        List<FlattenedHeader> headers,
        ParameterSchemaBase parameter,
        string headerName,
        RecordSchema innerRecordSchema,
        IReadOnlyList<string>? sheetHeaders)
    {
        var innerParameter = innerRecordSchema.ParameterSchemata[0];
        var innerName = HeaderNameOf(innerParameter);
        var length = ResolveLength(parameter, headerName, sheetHeaders, ElementHeaderShape.SingleValueRecord, innerName);
        var elementDateTimeFormat = FindDateTimeFormat(innerParameter);

        for (var i = 0; i < length; ++i)
        {
            var elementHeader = FormattableString.Invariant($"{headerName}[{i}]");
            headers.Add(new(elementHeader, elementDateTimeFormat, $"{elementHeader}.{innerName}"));
        }
    }

    private static string HeaderNameOf(ParameterSchemaBase parameter)
    {
        return parameter.TryGetAttributeValue<ColumnNameAttribute, string>(0, out var columnName)
            ? columnName
            : parameter.ParameterName.Name;
    }

    private static bool IsSingleValueRecord(RecordSchema recordSchema)
    {
        return RecordTypeChecker.IsSingleValueRecord(recordSchema.NamedTypeSymbol, recordSchema.ParameterSchemata);
    }

    private static string? FindDateTimeFormat(ParameterSchemaBase parameter)
    {
        return parameter.TryGetAttributeValue<DateTimeFormatAttribute, string>(out var format)
            ? format
            : null;
    }

    private static int ResolveLength(
        ParameterSchemaBase parameter,
        string headerName,
        IReadOnlyList<string>? sheetHeaders,
        ElementHeaderShape elementHeaderShape,
        string? singleValueInnerName = null)
    {
        var bounds = LengthBounds.Find(parameter.AttributeList);
        if (sheetHeaders is null)
        {
            return bounds?.Maximum ?? 1;
        }

        var count = 0;
        while (true)
        {
            var indexedHeader = FormattableString.Invariant($"{headerName}[{count}]");
            var present = IsIndexedElementPresent(sheetHeaders, indexedHeader, elementHeaderShape, singleValueInnerName);
            if (!present)
            {
                break;
            }

            count++;
        }

        // 모자란 번호 컬럼까지 필요한 헤더로 돌려주어 '시트에 헤더가 없다' 는 오류로 알리게 한다. [Length] 가 없으면 [0] 은 있어야 한다.
        var minimum = bounds?.Minimum ?? 1;
        if (count < minimum)
        {
            return minimum;
        }

        if (bounds is not null && count > bounds.Maximum)
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.IndexedHeaderExceedsLength,
                headerName,
                bounds.Maximum,
                FormattableString.Invariant($"{headerName}[{bounds.Maximum}]")));
        }

        var indexedPrefix = headerName + "[";
        foreach (var header in sheetHeaders)
        {
            if (!header.StartsWith(indexedPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            var close = header.IndexOf(']', indexedPrefix.Length);
            if (close < 0)
            {
                continue;
            }

            var indexText = header.Substring(indexedPrefix.Length, close - indexedPrefix.Length);
            var isIndex = int.TryParse(indexText, NumberStyles.None, CultureInfo.InvariantCulture, out var index);
            if (!isIndex || index < count)
            {
                continue;
            }

            if (bounds is not null && index >= bounds.Maximum)
            {
                throw new InvalidOperationException(string.Format(
                    CultureInfo.CurrentCulture,
                    Messages.Composite.IndexedHeaderExceedsLength,
                    headerName,
                    bounds.Maximum,
                    header));
            }

            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.IndexedHeadersNotContiguous,
                headerName,
                count,
                header));
        }

        return count;
    }

    private static bool IsIndexedElementPresent(
        IReadOnlyList<string> sheetHeaders,
        string indexedHeader,
        ElementHeaderShape elementHeaderShape,
        string? singleValueInnerName)
    {
        return elementHeaderShape switch
        {
            ElementHeaderShape.Scalar => sheetHeaders.Contains(indexedHeader, StringComparer.Ordinal),
            ElementHeaderShape.SingleValueRecord => sheetHeaders.Contains(indexedHeader, StringComparer.Ordinal) ||
                                                    sheetHeaders.Contains(indexedHeader + "." + singleValueInnerName, StringComparer.Ordinal),
            _ => sheetHeaders.Any(header => header.StartsWith(indexedHeader + ".", StringComparison.Ordinal)),
        };
    }
}

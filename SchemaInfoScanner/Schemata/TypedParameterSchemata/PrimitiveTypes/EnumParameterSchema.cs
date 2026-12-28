using System.Globalization;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Schemata.AttributeCheckers;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.PrimitiveTypes;

public sealed record EnumParameterSchema(
    ParameterName ParameterName,
    INamedTypeSymbol NamedTypeSymbol,
    IReadOnlyList<AttributeInfo> AttributeList)
    : ParameterSchemaBase(ParameterName, NamedTypeSymbol, AttributeList)
{
    protected override void OnCheckCompatibility(CompatibilityContext context)
    {
        var cell = context.Consume();
        var value = cell.Value;

        var member = NamedTypeSymbol.GetMembers()
            .OfType<IFieldSymbol>()
            .Where(x => x.IsConst)
            .FirstOrDefault(x => x.Name == value);

        if (member is null)
        {
            // 로더가 키와 외래 키 enum 셀의 숫자를 기반 정수 타입으로 읽어 캐스팅하므로 추출도 그 타입으로 읽히는 값만 받는다.
            // 추출은 외래 키가 가리키는 컬럼을 모르므로 그 enum 을 [Key] 로 쓰는 레코드가 있을 때만 외래 키 셀의 숫자를 받는다.
            var columnAttributeList = context.SingleValueRecordAttributeList ?? AttributeList;
            var isForeignKey = AttributeAccessors.HasAttribute<ForeignKeyAttribute>(columnAttributeList) ||
                               AttributeAccessors.HasAttribute<SwitchForeignKeyAttribute>(columnAttributeList);
            var isForeignKeyOfKeyEnum = isForeignKey && context.MetadataCatalogs.RecordSchemaCatalog.IsKeyEnum(NamedTypeSymbol);
            var readsNumber = AttributeAccessors.HasAttribute<KeyAttribute>(columnAttributeList) || isForeignKeyOfKeyEnum;
            var isAccepted = readsNumber && IsUnderlyingInteger(NamedTypeSymbol, value);
            if (!isAccepted)
            {
                var enumName = new EnumName(NamedTypeSymbol);
                var underlyingTypeName = NamedTypeSymbol.EnumUnderlyingType!.ToDisplayString();

                throw CellValueErrors.NotEnumMember(cell, ColumnNameOf(cell), enumName.FullName, underlyingTypeName, readsNumber);
            }
        }

        if (this.HasAttribute<RangeAttribute>())
        {
            RangeAttributeChecker.CheckEnum(this, value, NamedTypeSymbol, cell);
        }

        context.Collect(value, DuplicateKeyOf(member, value));
    }

    // 집합의 원소나 딕셔너리의 키가 겹치는지는 로더처럼 읽은 값으로 견준다.
    private static object DuplicateKeyOf(IFieldSymbol? member, string value)
    {
        if (member is null)
        {
            return Int128.Parse(value, CultureInfo.InvariantCulture);
        }

        // 멤버의 값이 추출기가 읽지 않은 파일의 상수이면 값을 알 수 없어 이름으로 견준다.
        if (!member.HasConstantValue)
        {
            return value;
        }

        var number = Convert.ToString(member.ConstantValue, CultureInfo.InvariantCulture)!;

        return Int128.Parse(number, CultureInfo.InvariantCulture);
    }

    private static bool IsUnderlyingInteger(INamedTypeSymbol enumType, string value)
    {
        switch (enumType.EnumUnderlyingType?.SpecialType)
        {
            case SpecialType.System_SByte:
                return IntegerCell.TryParseWithoutWhiteSpace<sbyte>(value, out _);
            case SpecialType.System_Byte:
                return IntegerCell.TryParseWithoutWhiteSpace<byte>(value, out _);
            case SpecialType.System_Int16:
                return IntegerCell.TryParseWithoutWhiteSpace<short>(value, out _);
            case SpecialType.System_UInt16:
                return IntegerCell.TryParseWithoutWhiteSpace<ushort>(value, out _);
            case SpecialType.System_UInt32:
                return IntegerCell.TryParseWithoutWhiteSpace<uint>(value, out _);
            case SpecialType.System_Int64:
                return IntegerCell.TryParseWithoutWhiteSpace<long>(value, out _);
            case SpecialType.System_UInt64:
                return IntegerCell.TryParseWithoutWhiteSpace<ulong>(value, out _);
            default:
                return IntegerCell.TryParseWithoutWhiteSpace<int>(value, out _);
        }
    }
}

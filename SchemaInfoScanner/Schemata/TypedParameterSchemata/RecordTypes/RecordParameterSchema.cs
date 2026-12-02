using Microsoft.CodeAnalysis;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Schemata.AttributeCheckers;
using SchemaInfoScanner.TypeCheckers;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;

public sealed record RecordParameterSchema(
    ParameterName ParameterName,
    INamedTypeSymbol NamedTypeSymbol,
    IReadOnlyList<AttributeInfo> AttributeList,
    IReadOnlyList<ParameterSchemaBase> ParameterSchemata,
    bool AllowsNull = false)
    : ParameterSchemaBase(ParameterName, NamedTypeSymbol, AttributeList)
{
    // 값이 여럿인 레코드의 ? 는 SupportedTypeChecker 가 NullableRecordNotSupported 로 거부한다.
    public override bool IsNullable()
    {
        return AllowsNull && IsSingleValueRecord();
    }

    public bool IsSingleValueRecord()
    {
        return RecordTypeChecker.IsSingleValueRecord(NamedTypeSymbol, ParameterSchemata);
    }

    protected override void OnCheckCompatibility(CompatibilityContext context)
    {
        var previousPath = context.EnterPath(ColumnName + ".");
        CheckParameters(context);
        context.RestorePath(previousPath);
    }

    public void CheckParameters(CompatibilityContext context)
    {
        if (IsNullable())
        {
            var result = NullStringAttributeChecker.Check(this, context.Current.Value);
            if (result.IsNull)
            {
                context.ConsumeNull();

                return;
            }
        }

        foreach (var schema in ParameterSchemata)
        {
            schema.CheckCompatibility(context);
        }

        ColumnComparisonChecker.Check(ParameterSchemata, context);
    }
}

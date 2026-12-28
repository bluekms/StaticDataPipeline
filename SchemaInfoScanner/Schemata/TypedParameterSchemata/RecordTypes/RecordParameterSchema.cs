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

        var errorCount = context.Errors?.Count ?? 0;
        var previousAttributeList = context.SingleValueRecordAttributeList;
        context.SingleValueRecordAttributeList = IsSingleValueRecord() ? AttributeList : null;
        try
        {
            foreach (var schema in ParameterSchemata)
            {
                schema.CheckCompatibilityOrCollect(context);
            }
        }
        finally
        {
            context.SingleValueRecordAttributeList = previousAttributeList;
        }

        // 읽지 못한 셀이 있으면 두 컬럼을 견주지 않는다.
        if (context.Errors is not null && context.Errors.Count > errorCount)
        {
            return;
        }

        ColumnComparisonChecker.Check(ParameterSchemata, context);
    }
}

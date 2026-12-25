using Microsoft.CodeAnalysis;

namespace Sdp.SourceGenerator;

internal static class SdpDiagnostics
{
    public const string Category = "Sdp.SourceGenerator";

    public static readonly DiagnosticDescriptor RecordMustBePartial = new(
        id: "SDP0001",
        title: "StaticDataRecord must be partial",
        messageFormat: new LocalizedDiagnosticMessage(nameof(RecordMustBePartial)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ContainingTypeMustBePartial = new(
        id: "SDP0002",
        title: "Containing type must be partial",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ContainingTypeMustBePartial)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MultipleKeyAttributes = new(
        id: "SDP0003",
        title: "Only one [Key] attribute is allowed per record",
        messageFormat: new LocalizedDiagnosticMessage(nameof(MultipleKeyAttributes)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor UnsupportedMapperParameter = new(
        id: "SDP0004",
        title: "CSV mapper does not support this parameter",
        messageFormat: new LocalizedDiagnosticMessage(nameof(UnsupportedMapperParameter)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RecordMustHaveSinglePrimaryConstructor = new(
        id: "SDP0006",
        title: "Type must declare a primary constructor",
        messageFormat: new LocalizedDiagnosticMessage(nameof(RecordMustHaveSinglePrimaryConstructor)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor NullableCollectionNotSupported = new(
        id: "SDP0008",
        title: "Collection parameter cannot be nullable",
        messageFormat: new LocalizedDiagnosticMessage(nameof(NullableCollectionNotSupported)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SingleColumnCollectionNotAllowedOnDictionary = new(
        id: "SDP0009",
        title: "SingleColumnCollection cannot be used on FrozenDictionary",
        messageFormat: new LocalizedDiagnosticMessage(nameof(SingleColumnCollectionNotAllowedOnDictionary)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RangeBoundOutOfTypeRange = new(
        id: "SDP0010",
        title: "Range bound cannot be read as the parameter type or is out of its range",
        messageFormat: new LocalizedDiagnosticMessage(nameof(RangeBoundOutOfTypeRange)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RedundantStringRange = new(
        id: "SDP0011",
        title: "Use the numeric [Range] form instead of the string form",
        messageFormat: new LocalizedDiagnosticMessage(nameof(RedundantStringRange)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RecordCannotBeGeneric = new(
        id: "SDP0012",
        title: "Generation target cannot be generic",
        messageFormat: new LocalizedDiagnosticMessage(nameof(RecordCannotBeGeneric)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor LengthMustBePositive = new(
        id: "SDP0014",
        title: "Length maximum must be at least 1",
        messageFormat: new LocalizedDiagnosticMessage(nameof(LengthMustBePositive)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RangeMinimumExceedsMaximum = new(
        id: "SDP0015",
        title: "Range minimum must not exceed maximum",
        messageFormat: new LocalizedDiagnosticMessage(nameof(RangeMinimumExceedsMaximum)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor AttributeNotApplicable = new(
        id: "SDP0016",
        title: "Attribute is not applicable to this parameter type",
        messageFormat: new LocalizedDiagnosticMessage(nameof(AttributeNotApplicable)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor FrozenDictionaryValueMustHaveSingleKey = new(
        id: "SDP0017",
        title: "FrozenDictionary value record must have exactly one [Key] parameter",
        messageFormat: new LocalizedDiagnosticMessage(nameof(FrozenDictionaryValueMustHaveSingleKey)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor FrozenDictionaryKeyTypeMismatch = new(
        id: "SDP0018",
        title: "FrozenDictionary key type must match the value record's [Key] parameter",
        messageFormat: new LocalizedDiagnosticMessage(nameof(FrozenDictionaryKeyTypeMismatch)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor LengthMinimumMustBeNonNegative = new(
        id: "SDP0019",
        title: "Length minimum must be non-negative",
        messageFormat: new LocalizedDiagnosticMessage(nameof(LengthMinimumMustBeNonNegative)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor AttributeArgumentMustNotBeNull = new(
        id: "SDP0020",
        title: "Attribute argument must not be null",
        messageFormat: new LocalizedDiagnosticMessage(nameof(AttributeArgumentMustNotBeNull)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SingleValueRecordInnerMustBeNonNullable = new(
        id: "SDP0021",
        title: "Strongly typed wrapper cannot wrap a nullable value",
        messageFormat: new LocalizedDiagnosticMessage(nameof(SingleValueRecordInnerMustBeNonNullable)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor KeyMustBeNonNullable = new(
        id: "SDP0022",
        title: "[Key] parameter cannot be nullable",
        messageFormat: new LocalizedDiagnosticMessage(nameof(KeyMustBeNonNullable)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ComparisonColumnNotFound = new(
        id: "SDP0023",
        title: "Compared column must be a parameter of the same record",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ComparisonColumnNotFound)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ComparisonColumnTypeMismatch = new(
        id: "SDP0024",
        title: "Compared columns must have the same type",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ComparisonColumnTypeMismatch)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ComparisonColumnNotComparable = new(
        id: "SDP0025",
        title: "Compared column must not be a collection or an ignored parameter",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ComparisonColumnNotComparable)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ComparisonColumnIsSelf = new(
        id: "SDP0026",
        title: "Column cannot be compared with itself",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ComparisonColumnIsSelf)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ComparisonDeclaredOnBothColumns = new(
        id: "SDP0027",
        title: "Same comparison is declared on both columns",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ComparisonDeclaredOnBothColumns)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IntervalColumnNotFound = new(
        id: "SDP0028",
        title: "Interval column must be a parameter of the record",
        messageFormat: new LocalizedDiagnosticMessage(nameof(IntervalColumnNotFound)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IntervalColumnTypeNotSupported = new(
        id: "SDP0029",
        title: "Interval start and end must be ordered columns of the same type",
        messageFormat: new LocalizedDiagnosticMessage(nameof(IntervalColumnTypeNotSupported)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IntervalGroupByNotSupported = new(
        id: "SDP0030",
        title: "Interval GroupBy must be a single-value column and cannot be nullable",
        messageFormat: new LocalizedDiagnosticMessage(nameof(IntervalGroupByNotSupported)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IntervalInclusiveGapRequiresInteger = new(
        id: "SDP0031",
        title: "EndInclusive with AllowGap = false requires an integer column",
        messageFormat: new LocalizedDiagnosticMessage(nameof(IntervalInclusiveGapRequiresInteger)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IntervalColumnsMustDiffer = new(
        id: "SDP0032",
        title: "Interval start and end must be different columns",
        messageFormat: new LocalizedDiagnosticMessage(nameof(IntervalColumnsMustDiffer)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RecordParameterTypeHasNoParameters = new(
        id: "SDP0033",
        title: "Record used as a parameter type must have a parameter without [Ignore]",
        messageFormat: new LocalizedDiagnosticMessage(nameof(RecordParameterTypeHasNoParameters)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor LengthRangeBoundsMustDiffer = new(
        id: "SDP0034",
        title: "Length range bounds must differ",
        messageFormat: new LocalizedDiagnosticMessage(nameof(LengthRangeBoundsMustDiffer)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RecordMustBeSealed = new(
        id: "SDP0035",
        title: "StaticDataRecord must be sealed",
        messageFormat: new LocalizedDiagnosticMessage(nameof(RecordMustBeSealed)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor KeyOnIgnoredParameter = new(
        id: "SDP0036",
        title: "[Key] and [Ignore] are used on the same parameter",
        messageFormat: new LocalizedDiagnosticMessage(nameof(KeyOnIgnoredParameter)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor KeyEnumMemberWithoutValue = new(
        id: "SDP0037",
        title: "Member of an enum used as [Key] must have an explicit value",
        messageFormat: new LocalizedDiagnosticMessage(nameof(KeyEnumMemberWithoutValue)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableSetRecordMustBePartial = new(
        id: "SDP0202",
        title: "TableSet record must be partial",
        messageFormat: new LocalizedDiagnosticMessage(nameof(TableSetRecordMustBePartial)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataTableMustBePartial = new(
        id: "SDP0203",
        title: "Type derived from StaticDataTable must be partial",
        messageFormat: new LocalizedDiagnosticMessage(nameof(StaticDataTableMustBePartial)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeySwitchConflict = new(
        id: "SDP0204",
        title: "[ForeignKey] and [SwitchForeignKey] cannot coexist",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ForeignKeySwitchConflict)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyTargetNotFound = new(
        id: "SDP0205",
        title: "Foreign key target TableSet parameter not found",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ForeignKeyTargetNotFound)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyTargetColumnNotFound = new(
        id: "SDP0206",
        title: "Foreign key target column not found",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ForeignKeyTargetColumnNotFound)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyTargetIsSingleColumnCollection = new(
        id: "SDP0207",
        title: "Foreign key target is SingleColumnCollection",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ForeignKeyTargetIsSingleColumnCollection)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyDuplicateConditionValue = new(
        id: "SDP0208",
        title: "SwitchForeignKey duplicate condition value",
        messageFormat: new LocalizedDiagnosticMessage(nameof(SwitchForeignKeyDuplicateConditionValue)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionColumnNotFound = new(
        id: "SDP0209",
        title: "SwitchForeignKey condition column not found",
        messageFormat: new LocalizedDiagnosticMessage(nameof(SwitchForeignKeyConditionColumnNotFound)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionColumnMismatch = new(
        id: "SDP0210",
        title: "SwitchForeignKey condition columns must be identical",
        messageFormat: new LocalizedDiagnosticMessage(nameof(SwitchForeignKeyConditionColumnMismatch)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyColumnTypeMismatch = new(
        id: "SDP0211",
        title: "Foreign key column type does not match target column type",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ForeignKeyColumnTypeMismatch)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionValueInvalid = new(
        id: "SDP0212",
        title: "SwitchForeignKey condition value never matches the enum condition column at load",
        messageFormat: new LocalizedDiagnosticMessage(nameof(SwitchForeignKeyConditionValueInvalid)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableSetParameterMustBeStaticDataTable = new(
        id: "SDP0213",
        title: "TableSet parameter must be a type derived from StaticDataTable",
        messageFormat: new LocalizedDiagnosticMessage(nameof(TableSetParameterMustBeStaticDataTable)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyTargetColumnIsCollection = new(
        id: "SDP0214",
        title: "Foreign key target column is a collection type",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ForeignKeyTargetColumnIsCollection)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableRecordMustHaveStaticDataRecordAttribute = new(
        id: "SDP0215",
        title: "Table record type must have [StaticDataRecord]",
        messageFormat: new LocalizedDiagnosticMessage(nameof(TableRecordMustHaveStaticDataRecordAttribute)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableSetMustBeRecordInCurrentCompilation = new(
        id: "SDP0216",
        title: "TableSet must be a record declared in this project",
        messageFormat: new LocalizedDiagnosticMessage(nameof(TableSetMustBeRecordInCurrentCompilation)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableMustBeDeclaredInCurrentCompilation = new(
        id: "SDP0217",
        title: "TableSet parameter table must be declared in this project",
        messageFormat: new LocalizedDiagnosticMessage(nameof(TableMustBeDeclaredInCurrentCompilation)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataManagerTypeArgumentMustBeClosed = new(
        id: "SDP0218",
        title: "StaticDataManager type arguments must be closed types",
        messageFormat: new LocalizedDiagnosticMessage(nameof(StaticDataManagerTypeArgumentMustBeClosed)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataManagerMustBePartial = new(
        id: "SDP0219",
        title: "Type derived from StaticDataManager must be partial",
        messageFormat: new LocalizedDiagnosticMessage(nameof(StaticDataManagerMustBePartial)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyIntegralConditionValueInvalid = new(
        id: "SDP0220",
        title: "SwitchForeignKey condition value never matches the integral condition column at load",
        messageFormat: new LocalizedDiagnosticMessage(nameof(SwitchForeignKeyIntegralConditionValueInvalid)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyBoolConditionValueInvalid = new(
        id: "SDP0221",
        title: "SwitchForeignKey condition value never matches the bool condition column at load",
        messageFormat: new LocalizedDiagnosticMessage(nameof(SwitchForeignKeyBoolConditionValueInvalid)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyCharConditionValueInvalid = new(
        id: "SDP0222",
        title: "SwitchForeignKey condition value never matches the char condition column at load",
        messageFormat: new LocalizedDiagnosticMessage(nameof(SwitchForeignKeyCharConditionValueInvalid)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyGuidConditionValueInvalid = new(
        id: "SDP0223",
        title: "SwitchForeignKey condition value never matches the Guid condition column at load",
        messageFormat: new LocalizedDiagnosticMessage(nameof(SwitchForeignKeyGuidConditionValueInvalid)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionColumnIsCollection = new(
        id: "SDP0224",
        title: "SwitchForeignKey condition column must not be a collection",
        messageFormat: new LocalizedDiagnosticMessage(nameof(SwitchForeignKeyConditionColumnIsCollection)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyEquivalentConditionValue = new(
        id: "SDP0225",
        title: "SwitchForeignKey equivalent condition value",
        messageFormat: new LocalizedDiagnosticMessage(nameof(SwitchForeignKeyEquivalentConditionValue)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionColumnTypeNotSupported = new(
        id: "SDP0227",
        title: "SwitchForeignKey condition column must be a single-value type",
        messageFormat: new LocalizedDiagnosticMessage(nameof(SwitchForeignKeyConditionColumnTypeNotSupported)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionValueNotParsable = new(
        id: "SDP0228",
        title: "SwitchForeignKey condition value cannot be parsed as the condition column type",
        messageFormat: new LocalizedDiagnosticMessage(nameof(SwitchForeignKeyConditionValueNotParsable)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyInsideTypeBrandingRecord = new(
        id: "SDP0229",
        title: "ForeignKey cannot be used inside a strongly typed wrapper",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ForeignKeyInsideTypeBrandingRecord)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyOnIgnoredParameter = new(
        id: "SDP0230",
        title: "ForeignKey cannot be used on an ignored parameter",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ForeignKeyOnIgnoredParameter)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableSetParameterMustBeNonNullable = new(
        id: "SDP0231",
        title: "TableSet parameter cannot be nullable",
        messageFormat: new LocalizedDiagnosticMessage(nameof(TableSetParameterMustBeNonNullable)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataTableMustDeriveDirectly = new(
        id: "SDP0232",
        title: "Table must derive directly from StaticDataTable",
        messageFormat: new LocalizedDiagnosticMessage(nameof(StaticDataTableMustDeriveDirectly)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyTargetEnumMemberWithoutValue = new(
        id: "SDP0233",
        title: "Member of an enum targeted by a numeric or string foreign key must have an explicit value",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ForeignKeyTargetEnumMemberWithoutValue)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ViewSetRecordMustBePartial = new(
        id: "SDP0301",
        title: "ViewSet record must be partial",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ViewSetRecordMustBePartial)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ViewSetParameterMustBeNonNullable = new(
        id: "SDP0302",
        title: "ViewSet parameter cannot be nullable",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ViewSetParameterMustBeNonNullable)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataViewMustBePartial = new(
        id: "SDP0303",
        title: "Type derived from StaticDataView must be partial",
        messageFormat: new LocalizedDiagnosticMessage(nameof(StaticDataViewMustBePartial)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataViewMustHaveTableSetConstructor = new(
        id: "SDP0304",
        title: "Type derived from StaticDataView must have a single constructor accepting TTableSet",
        messageFormat: new LocalizedDiagnosticMessage(nameof(StaticDataViewMustHaveTableSetConstructor)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ViewSetParameterMustBeStaticDataView = new(
        id: "SDP0305",
        title: "ViewSet parameter must be a type derived from StaticDataView",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ViewSetParameterMustBeStaticDataView)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ViewSetMustBeRecordInCurrentCompilation = new(
        id: "SDP0306",
        title: "ViewSet must be a record declared in this project",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ViewSetMustBeRecordInCurrentCompilation)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ViewSetSharedByDifferentTableSets = new(
        id: "SDP0307",
        title: "ViewSet cannot be shared by StaticDataManagers with different TableSets",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ViewSetSharedByDifferentTableSets)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: new LocalizedDiagnosticMessage(nameof(ViewSetSharedByDifferentTableSets) + "Description"));

    public static readonly DiagnosticDescriptor ViewTargetsDifferentTableSet = new(
        id: "SDP0308",
        title: "View must target the StaticDataManager's TableSet",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ViewTargetsDifferentTableSet)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: new LocalizedDiagnosticMessage(nameof(ViewTargetsDifferentTableSet) + "Description"));

    public static readonly DiagnosticDescriptor ViewMustBeDeclaredInCurrentCompilation = new(
        id: "SDP0309",
        title: "ViewSet parameter view must be declared in this project",
        messageFormat: new LocalizedDiagnosticMessage(nameof(ViewMustBeDeclaredInCurrentCompilation)),
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}

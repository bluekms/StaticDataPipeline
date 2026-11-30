using Microsoft.CodeAnalysis;

namespace Sdp.SourceGenerator;

internal static class SdpDiagnostics
{
    public const string Category = "Sdp.SourceGenerator";

    public static readonly DiagnosticDescriptor RecordMustBePartial = new(
        id: "SDP0001",
        title: "StaticDataRecord must be partial",
        messageFormat: "[StaticDataRecord]를 부착한 '{0}'은 partial로 선언되어야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ContainingTypeMustBePartial = new(
        id: "SDP0002",
        title: "Containing type must be partial",
        messageFormat: "Sdp 소스 생성 대상을 감싸는 타입 '{0}'은 partial로 선언되어야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MultipleKeyAttributes = new(
        id: "SDP0003",
        title: "Only one [Key] attribute is allowed per record",
        messageFormat: "record '{0}'에는 [Key]를 한 파라미터에만 부착할 수 있습니다 (현재 {1}개: {2})",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor UnsupportedMapperParameter = new(
        id: "SDP0004",
        title: "CSV mapper does not support this parameter",
        messageFormat: "record '{0}'의 파라미터 [{1}]은(는) CSV 매퍼가 지원하지 않는 타입/구성입니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor CountRangeAndLengthMutuallyExclusive = new(
        id: "SDP0005",
        title: "CountRange and Length are mutually exclusive",
        messageFormat: "record '{0}'의 파라미터 '{1}'은 [CountRange]와 [Length]를 함께 사용할 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RecordMustHaveSinglePrimaryConstructor = new(
        id: "SDP0006",
        title: "Record must declare a primary constructor",
        messageFormat: "record '{0}'은 primary 생성자가 선언되어야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor CountRangeRequiresSingleColumnCollection = new(
        id: "SDP0007",
        title: "CountRange requires SingleColumnCollection",
        messageFormat: "record '{0}'의 파라미터 '{1}'의 [CountRange]는 [SingleColumnCollection]과 함께만 사용할 수 있습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor NullableCollectionNotSupported = new(
        id: "SDP0008",
        title: "Collection parameter must not be nullable",
        messageFormat: "record '{0}'의 파라미터 '{1}'은 nullable 컬렉션이라 지원하지 않습니다 (컬렉션 자체는 non-nullable, 원소만 nullable 가능 - 예: ImmutableArray<int?>는 가능, ImmutableArray<int>?는 불가)",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SingleColumnCollectionNotAllowedOnDictionary = new(
        id: "SDP0009",
        title: "SingleColumnCollection cannot be applied to FrozenDictionary",
        messageFormat: "record '{0}'의 파라미터 '{1}'은 FrozenDictionary이므로 [SingleColumnCollection]을 사용할 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RangeBoundOutOfTypeRange = new(
        id: "SDP0010",
        title: "Range bound is out of the parameter type's range",
        messageFormat: "record '{0}'의 파라미터 '{1}'의 [Range] 경계값이 파라미터 타입의 표현 가능 범위를 벗어났습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RedundantTypedRange = new(
        id: "SDP0011",
        title: "Use the numeric [Range] form instead of the typed form",
        messageFormat: "record '{0}'의 파라미터 '{1}'의 [Range]는 typeof 인자 형태 대신 숫자 형태 [Range({2}, {3})]로 작성하세요",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RecordCannotBeGeneric = new(
        id: "SDP0012",
        title: "Generation target cannot be generic",
        messageFormat: "생성 대상 '{0}'은 제네릭 타입이거나 제네릭 타입 안에 중첩될 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor LengthAndSingleColumnCollectionMutuallyExclusive = new(
        id: "SDP0013",
        title: "Length and SingleColumnCollection are mutually exclusive",
        messageFormat: "record '{0}'의 파라미터 '{1}'은 [Length]와 [SingleColumnCollection]을 함께 사용할 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor LengthMustBePositive = new(
        id: "SDP0014",
        title: "Length must be at least 1",
        messageFormat: "record '{0}'의 파라미터 '{1}'의 [Length] 값은 1 이상이어야 합니다 (현재 {2})",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RangeMinimumExceedsMaximum = new(
        id: "SDP0015",
        title: "Range minimum must not exceed maximum",
        messageFormat: "record '{0}'의 파라미터 '{1}'의 범위 최솟값({2})이 최댓값({3})보다 큽니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor AttributeNotApplicable = new(
        id: "SDP0016",
        title: "Attribute is not applicable to this parameter type",
        messageFormat: "record '{0}'의 파라미터 '{1}'의 타입에는 [{2}]를 적용할 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor FrozenDictionaryValueMustHaveSingleKey = new(
        id: "SDP0017",
        title: "FrozenDictionary value record must have exactly one [Key] parameter",
        messageFormat: "record '{0}'의 파라미터 '{1}': FrozenDictionary value record '{2}'에는 [Key] 파라미터가 정확히 1개 선언되어야 합니다 (현재 {3}개)",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor FrozenDictionaryKeyTypeMismatch = new(
        id: "SDP0018",
        title: "FrozenDictionary key type must match the value record's [Key] parameter",
        messageFormat: "record '{0}'의 파라미터 '{1}': FrozenDictionary 키 타입 '{2}'은(는) value record '{3}'의 non-nullable [Key] 파라미터 '{4}' (type '{5}')와(과) 일치해야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor CountRangeMustBeNonNegative = new(
        id: "SDP0019",
        title: "CountRange bounds must be non-negative",
        messageFormat: "record '{0}'의 파라미터 '{1}'의 [CountRange] 경계({2}, {3})는 음수일 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor AttributeArgumentMustNotBeNull = new(
        id: "SDP0020",
        title: "Attribute argument must not be null",
        messageFormat: "record '{0}'의 파라미터 '{1}'의 [{2}]에는 null 인자를 줄 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SingleValueRecordInnerMustBeNonNullable = new(
        id: "SDP0021",
        title: "Single-value record must wrap a non-nullable value",
        messageFormat: "record '{0}'의 파라미터 '{1}'의 타입 '{2}'은(는) 값 하나를 감싼 record 인데 안쪽 파라미터 '{3}'이(가) nullable 입니다. 안쪽의 ? 를 지우고, 값이 없을 수 있는 자리에 '{2}?' 와 [NullString]을 붙이세요.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor KeyMustBeNonNullable = new(
        id: "SDP0022",
        title: "[Key] parameter must be non-nullable",
        messageFormat: "record '{0}'의 파라미터 '{1}'에는 [Key]가 붙어 있어 nullable 일 수 없습니다. 타입의 ? 를 지우세요.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ComparisonColumnNotFound = new(
        id: "SDP0023",
        title: "Compared column must be a parameter of the same record",
        messageFormat: "record '{0}'의 파라미터 '{1}'의 [{2}]가 가리키는 '{3}'은(는) 같은 record 의 파라미터가 아닙니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ComparisonColumnTypeMismatch = new(
        id: "SDP0024",
        title: "Compared columns must have the same type",
        messageFormat: "record '{0}'의 파라미터 '{1}'의 [{2}]가 가리키는 '{3}'의 타입 '{4}'이(가) '{1}'의 타입 '{5}'과(와) 다릅니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ComparisonColumnNotComparable = new(
        id: "SDP0025",
        title: "Compared column must not be a collection or an ignored parameter",
        messageFormat: "record '{0}'의 파라미터 '{1}'의 [{2}]가 가리키는 '{3}'은(는) 컬렉션이거나 [Ignore]가 붙어 있어 비교할 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ComparisonColumnIsSelf = new(
        id: "SDP0026",
        title: "Column cannot be compared with itself",
        messageFormat: "record '{0}'의 파라미터 '{1}'의 [{2}]가 자기 자신을 가리킵니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ComparisonDeclaredOnBothColumns = new(
        id: "SDP0027",
        title: "Same comparison is declared on both columns",
        messageFormat: "record '{0}'의 파라미터 '{1}'의 [{2}]는 '{3}'의 [{4}]와 같은 비교입니다. 한쪽에만 붙이면 됩니다.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IntervalColumnNotFound = new(
        id: "SDP0028",
        title: "Interval column must be a parameter of the record",
        messageFormat: "record '{0}'의 [Interval]이 가리키는 '{1}'은(는) 그 record 의 파라미터가 아니거나 [Ignore]가 붙어 있습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IntervalColumnTypeNotSupported = new(
        id: "SDP0029",
        title: "Interval start and end must be ordered columns of the same type",
        messageFormat: "record '{0}'의 [Interval]: '{1}' (타입 '{2}')와(과) '{3}' (타입 '{4}')은(는) 타입이 같은 숫자, char, 날짜, 시간, enum 파라미터여야 하고 '{1}'은(는) nullable 일 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IntervalGroupByNotSupported = new(
        id: "SDP0030",
        title: "Interval GroupBy must be a non-nullable single-value column",
        messageFormat: "record '{0}'의 [Interval]: GroupBy 파라미터 '{1}'은(는) nullable 이 아닌 값 하나짜리 파라미터여야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IntervalInclusiveGapRequiresInteger = new(
        id: "SDP0031",
        title: "EndInclusive with AllowGap = false requires an integer column",
        messageFormat: "record '{0}'의 [Interval]: EndInclusive = true 와 AllowGap = false 를 함께 쓰는 것은 정수 타입에서만 됩니다 (현재 '{1}')",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IntervalColumnsMustDiffer = new(
        id: "SDP0032",
        title: "Interval start and end must be different columns",
        messageFormat: "record '{0}'의 [Interval]이 시작과 끝에 같은 파라미터 '{1}'을(를) 씁니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableSetRecordMustBePartial = new(
        id: "SDP0202",
        title: "TableSet record must be partial",
        messageFormat: "TableSet record '{0}'은 partial로 선언되어야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataTableMustBePartial = new(
        id: "SDP0203",
        title: "StaticDataTable subclass must be partial",
        messageFormat: "StaticDataTable을 상속한 '{0}'은 partial로 선언되어야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeySwitchConflict = new(
        id: "SDP0204",
        title: "[ForeignKey] and [SwitchForeignKey] cannot coexist",
        messageFormat: "record '{0}'의 파라미터 '{1}'에 [ForeignKey]와 [SwitchForeignKey]가 함께 부착될 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyTargetNotFound = new(
        id: "SDP0205",
        title: "Foreign key target TableSet member not found",
        messageFormat: "FK 타겟 TableSet 멤버 '{0}'을 TableSet에서 찾을 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyTargetColumnNotFound = new(
        id: "SDP0206",
        title: "Foreign key target column not found",
        messageFormat: "FK 타겟 컬럼 '{0}'을 record '{1}'에서 찾을 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyTargetIsSingleColumnCollection = new(
        id: "SDP0207",
        title: "Foreign key target is SingleColumnCollection",
        messageFormat: "FK 타겟 컬럼 '{0}' (record '{1}')은 [SingleColumnCollection]이라 FK 대상이 될 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyDuplicateConditionValue = new(
        id: "SDP0208",
        title: "SwitchForeignKey duplicate condition value",
        messageFormat: "record '{0}'의 파라미터 '{1}'에서 (ConditionColumn='{2}', ConditionValue='{3}') 조합이 중복됩니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionColumnNotFound = new(
        id: "SDP0209",
        title: "SwitchForeignKey condition column not found",
        messageFormat: "SwitchForeignKey의 조건 컬럼 '{0}'을 record '{1}'에서 찾을 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionColumnMismatch = new(
        id: "SDP0210",
        title: "SwitchForeignKey condition columns must be identical",
        messageFormat: "record '{0}'의 파라미터 '{1}'에 부착된 [SwitchForeignKey]들은 모두 같은 조건 컬럼을 사용해야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyColumnTypeMismatch = new(
        id: "SDP0211",
        title: "Foreign key column type does not match target column type",
        messageFormat: "FK 파라미터 '{0}' (type '{1}')의 타입이 타겟 컬럼 '{2}' (record '{3}', type '{4}')의 타입과 일치하지 않습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionValueInvalid = new(
        id: "SDP0212",
        title: "SwitchForeignKey condition value can never match the enum condition column",
        messageFormat: "record '{0}'의 [SwitchForeignKey] ConditionValue '{1}'은 조건 컬럼 '{2}' (enum '{3}')의 멤버명/숫자값과 일치하지 않아 런타임에 절대 매칭되지 않습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableSetMemberMustBeStaticDataTable = new(
        id: "SDP0213",
        title: "TableSet member must be a StaticDataTable subclass",
        messageFormat: "TableSet 파라미터 '{0}' (type '{1}')은 StaticDataTable 서브클래스여야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyTargetColumnIsCollection = new(
        id: "SDP0214",
        title: "Foreign key target column is a collection type",
        messageFormat: "FK 타겟 컬럼 '{0}' (record '{1}')은 컬렉션 타입이라 FK 대상이 될 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableRecordMustHaveStaticDataRecordAttribute = new(
        id: "SDP0215",
        title: "Table record type must have [StaticDataRecord]",
        messageFormat: "테이블 '{0}'의 record 타입 '{1}'에 [StaticDataRecord]가 부착되어야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableSetMustBeRecordInCurrentCompilation = new(
        id: "SDP0216",
        title: "TableSet must be a record declared in the current compilation",
        messageFormat: "TableSet '{0}'은 현재 컴파일레이션에 선언된 record여야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableMustBeDeclaredInCurrentCompilation = new(
        id: "SDP0217",
        title: "TableSet member table must be declared in the current compilation",
        messageFormat: "TableSet 멤버 '{0}'의 테이블 타입 '{1}'은 현재 컴파일레이션에 선언되어야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataManagerTypeArgumentMustBeClosed = new(
        id: "SDP0218",
        title: "StaticDataManager type arguments must be closed types",
        messageFormat: "StaticDataManager를 상속한 '{0}'의 타입 인자가 타입 파라미터('{1}')입니다. 닫힌 타입으로 직접 상속해야 소스가 생성됩니다.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataManagerMustBePartial = new(
        id: "SDP0219",
        title: "StaticDataManager subclass must be partial",
        messageFormat: "StaticDataManager를 상속한 '{0}'은 partial로 선언되어야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyIntegralConditionValueInvalid = new(
        id: "SDP0220",
        title: "SwitchForeignKey condition value can never match the integral condition column",
        messageFormat: "record '{0}'의 [SwitchForeignKey] ConditionValue '{1}'은 조건 컬럼 '{2}' (정수 타입 '{3}')의 값으로 해석될 수 없어 런타임에 절대 매칭되지 않습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyBoolConditionValueInvalid = new(
        id: "SDP0221",
        title: "SwitchForeignKey condition value can never match the bool condition column",
        messageFormat: "record '{0}'의 [SwitchForeignKey] ConditionValue '{1}'은 bool로 해석될 수 없어 조건 컬럼 '{2}'과 런타임에 절대 매칭되지 않습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyCharConditionValueInvalid = new(
        id: "SDP0222",
        title: "SwitchForeignKey condition value can never match the char condition column",
        messageFormat: "record '{0}'의 [SwitchForeignKey] ConditionValue '{1}'은 한 글자가 아니라서 조건 컬럼 '{2}' (char)와 런타임에 절대 매칭되지 않습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyGuidConditionValueInvalid = new(
        id: "SDP0223",
        title: "SwitchForeignKey condition value can never match the Guid condition column",
        messageFormat: "record '{0}'의 [SwitchForeignKey] ConditionValue '{1}'은 Guid로 해석될 수 없어 조건 컬럼 '{2}'과 런타임에 절대 매칭되지 않습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionColumnIsCollection = new(
        id: "SDP0224",
        title: "SwitchForeignKey condition column must not be a collection",
        messageFormat: "record '{0}'의 [SwitchForeignKey] 조건 컬럼 '{1}' (type '{2}')은 컬렉션 타입이라 조건으로 사용할 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyEquivalentConditionValue = new(
        id: "SDP0225",
        title: "SwitchForeignKey equivalent condition value",
        messageFormat: "record '{0}' 파라미터 '{1}'의 ConditionValue '{3}'은 같은 컬럼('{2}')의 앞선 값 '{4}'와 같은 값으로 중복됩니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionColumnTypeNotSupported = new(
        id: "SDP0227",
        title: "SwitchForeignKey condition column must be a single-value type",
        messageFormat: "record '{0}'의 [SwitchForeignKey] 조건 컬럼 '{1}' (type '{2}')은 단일 값 타입이 아니라 조건으로 사용할 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionValueNotParsable = new(
        id: "SDP0228",
        title: "SwitchForeignKey condition value cannot be parsed as the condition column type",
        messageFormat: "record '{0}'의 [SwitchForeignKey] ConditionValue '{1}'은 조건 컬럼 '{2}' (type '{3}')의 값으로 해석될 수 없어 런타임에 절대 매칭되지 않습니다. 날짜·시간은 조건 컬럼의 포맷 attribute 와 같은 표기로 적습니다.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyInsideTypeBrandingRecord = new(
        id: "SDP0229",
        title: "ForeignKey cannot be applied inside a type branding record",
        messageFormat: "'{0}'는 타입 브랜딩 record 라서 안쪽 파라미터 '{1}'에 붙인 [{2}]는 검사되지 않습니다. '{0}' 타입으로 선언한 파라미터 중 검사가 필요한 곳 앞에 붙이세요.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyOnIgnoredParameter = new(
        id: "SDP0230",
        title: "ForeignKey cannot be applied to an ignored parameter",
        messageFormat: "record '{0}'의 [Ignore] 파라미터 '{1}'에 붙인 [{2}]는 검사되지 않습니다. 둘 중 하나를 지우세요.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableSetMemberMustBeNonNullable = new(
        id: "SDP0231",
        title: "TableSet member must be non-nullable",
        messageFormat: "TableSet 파라미터 '{0}' (type '{1}')은 non-nullable로 선언되어야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ViewSetRecordMustBePartial = new(
        id: "SDP0301",
        title: "ViewSet record must be partial",
        messageFormat: "ViewSet record '{0}'은 partial로 선언되어야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ViewSetMemberMustBeNonNullable = new(
        id: "SDP0302",
        title: "ViewSet member must be non-nullable",
        messageFormat: "ViewSet 파라미터 '{0}' (type '{1}')은 non-nullable로 선언되어야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataViewMustBePartial = new(
        id: "SDP0303",
        title: "StaticDataView subclass must be partial",
        messageFormat: "StaticDataView를 상속한 '{0}'은 partial로 선언되어야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataViewMustHaveTableSetConstructor = new(
        id: "SDP0304",
        title: "StaticDataView subclass must have a single constructor accepting TTableSet",
        messageFormat: "StaticDataView '{0}'은 '{1}' 한 개를 받는 단일 생성자를 가져야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ViewSetMemberMustBeStaticDataView = new(
        id: "SDP0305",
        title: "ViewSet member must be a StaticDataView subclass",
        messageFormat: "ViewSet 파라미터 '{0}' (type '{1}')은 StaticDataView 서브클래스여야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ViewSetMustBeRecordInCurrentCompilation = new(
        id: "SDP0306",
        title: "ViewSet must be a record declared in the current compilation",
        messageFormat: "ViewSet '{0}'은 현재 컴파일레이션에 선언된 record여야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private const string ViewSetSharedByDifferentTableSetsDescription =
        "생성되는 Build(TableSet, ILogger)의 시그니처가 TableSet 타입에 묶이므로 ViewSet 하나는 TableSet 하나에만 대응합니다. "
        + "서로 다른 TableSet을 쓰는 매니저가 같은 ViewSet을 공유하면 두 번째 Build를 생성할 수 없어 연쇄 컴파일 오류만 남습니다.";

    public static readonly DiagnosticDescriptor ViewSetSharedByDifferentTableSets = new(
        id: "SDP0307",
        title: "ViewSet cannot be shared by managers with different TableSets",
        messageFormat: "ViewSet '{0}'은 서로 다른 TableSet('{1}', '{2}')을 사용하는 매니저들이 공유할 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: ViewSetSharedByDifferentTableSetsDescription);

    private const string ViewTargetsDifferentTableSetDescription =
        "View 팩토리는 View가 상속한 StaticDataView<TTableSet>의 TableSet으로 생성되고, "
        + "ViewSet의 Build는 매니저의 TableSet으로 호출됩니다. "
        + "둘이 다르면 생성 코드에서 타입 불일치(CS0311)가 나거나 런타임에야 실패하므로 컴파일 시점에 차단합니다.";

    public static readonly DiagnosticDescriptor ViewTargetsDifferentTableSet = new(
        id: "SDP0308",
        title: "View must target the manager's TableSet",
        messageFormat: "ViewSet 파라미터 '{0}'의 View '{1}'은 TableSet '{2}'을(를) 대상으로 하지만, 매니저의 TableSet은 '{3}'입니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: ViewTargetsDifferentTableSetDescription);

    public static readonly DiagnosticDescriptor ViewMustBeDeclaredInCurrentCompilation = new(
        id: "SDP0309",
        title: "ViewSet member view must be declared in the current compilation",
        messageFormat: "ViewSet 파라미터 '{0}'의 View 타입 '{1}'은 현재 컴파일레이션에 선언되어야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}

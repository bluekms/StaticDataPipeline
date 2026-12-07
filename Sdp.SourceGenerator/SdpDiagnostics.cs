using Microsoft.CodeAnalysis;

namespace Sdp.SourceGenerator;

internal static class SdpDiagnostics
{
    public const string Category = "Sdp.SourceGenerator";

    public static readonly DiagnosticDescriptor RecordMustBePartial = new(
        id: "SDP0001",
        title: "StaticDataRecord must be partial",
        messageFormat: "[StaticDataRecord] 를 붙인 '{0}' 레코드는 partial 로 선언해야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ContainingTypeMustBePartial = new(
        id: "SDP0002",
        title: "Containing type must be partial",
        messageFormat: "Sdp 소스 생성 대상을 감싸는 '{0}' 타입은 partial 로 선언해야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MultipleKeyAttributes = new(
        id: "SDP0003",
        title: "Only one [Key] attribute is allowed per record",
        messageFormat: "레코드 '{0}'에는 [Key] 를 파라미터 하나에만 붙일 수 있습니다 (현재 {1}개: {2})",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor UnsupportedMapperParameter = new(
        id: "SDP0004",
        title: "CSV mapper does not support this parameter",
        messageFormat: "레코드 '{0}'의 파라미터 {1}: CSV 매퍼가 이 타입이나 구성을 지원하지 않습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor CountRangeAndLengthMutuallyExclusive = new(
        id: "SDP0005",
        title: "CountRange and Length are mutually exclusive",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': [CountRange] 와 [Length] 를 함께 붙일 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RecordMustHaveSinglePrimaryConstructor = new(
        id: "SDP0006",
        title: "Type must declare a primary constructor",
        messageFormat: "'{0}' 타입에는 primary 생성자를 선언해야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor CountRangeRequiresSingleColumnCollection = new(
        id: "SDP0007",
        title: "CountRange requires SingleColumnCollection",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': [CountRange] 는 [SingleColumnCollection] 과 함께만 붙일 수 있습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor NullableCollectionNotSupported = new(
        id: "SDP0008",
        title: "Collection parameter cannot be nullable",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': nullable 컬렉션은 지원하지 않습니다. 컬렉션은 nullable 일 수 없고 원소만 nullable 일 수 있습니다. 예: ImmutableArray<int?> 는 되고 ImmutableArray<int>? 는 안 됩니다.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SingleColumnCollectionNotAllowedOnDictionary = new(
        id: "SDP0009",
        title: "SingleColumnCollection cannot be used on FrozenDictionary",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': FrozenDictionary 에는 [SingleColumnCollection] 을 붙일 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RangeBoundOutOfTypeRange = new(
        id: "SDP0010",
        title: "Range bound cannot be read as the parameter type or is out of its range",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': [Range] 의 경계({2}, {3})를 '{4}' 타입의 값으로 읽을 수 없거나 그 타입의 범위를 벗어납니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RedundantTypedRange = new(
        id: "SDP0011",
        title: "Use the numeric [Range] form instead of the typed form",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}'의 [Range] 는 typeof 인자 형태 대신 숫자 형태로 작성하세요: [Range({2}, {3})]",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RecordCannotBeGeneric = new(
        id: "SDP0012",
        title: "Generation target cannot be generic",
        messageFormat: "생성 대상인 '{0}' 타입은 제네릭 타입이거나 제네릭 타입 안에 중첩될 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor LengthAndSingleColumnCollectionMutuallyExclusive = new(
        id: "SDP0013",
        title: "Length and SingleColumnCollection are mutually exclusive",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': [Length] 와 [SingleColumnCollection] 을 함께 붙일 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor LengthMustBePositive = new(
        id: "SDP0014",
        title: "Length must be at least 1",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}'의 [Length] 값은 1 이상이어야 합니다 (현재 값: {2})",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RangeMinimumExceedsMaximum = new(
        id: "SDP0015",
        title: "Range minimum must not exceed maximum",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}'의 범위 최솟값({2})이 최댓값({3})보다 큽니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor AttributeNotApplicable = new(
        id: "SDP0016",
        title: "Attribute is not applicable to this parameter type",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': '{3}' 타입에는 [{2}] Attribute 를 붙일 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor FrozenDictionaryValueMustHaveSingleKey = new(
        id: "SDP0017",
        title: "FrozenDictionary value record must have exactly one [Key] parameter",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': FrozenDictionary 의 값인 '{2}' 레코드에는 [Key] 파라미터를 정확히 1개 선언해야 합니다 (현재 개수: {3})",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor FrozenDictionaryKeyTypeMismatch = new(
        id: "SDP0018",
        title: "FrozenDictionary key type must match the value record's [Key] parameter",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': FrozenDictionary 의 키인 '{2}' 타입은 값 레코드 '{3}'의 [Key] 파라미터 '{4}'의 '{5}' 타입과 일치해야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor CountRangeMustBeNonNegative = new(
        id: "SDP0019",
        title: "CountRange bounds must be non-negative",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}'의 [CountRange] 경계({2}, {3})는 음수일 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor AttributeArgumentMustNotBeNull = new(
        id: "SDP0020",
        title: "Attribute argument must not be null",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}'의 [{2}] Attribute 에는 null 인자를 줄 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SingleValueRecordInnerMustBeNonNullable = new(
        id: "SDP0021",
        title: "Strongly typed wrapper cannot wrap a nullable value",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': '{2}' 타입은 강타입 래퍼인데 안쪽 파라미터 '{3}'의 타입이 nullable 입니다. 안쪽의 ? 를 지우고, 값이 없을 수 있는 자리는 '{2}?' 타입으로 선언하고 [NullString] 을 붙이세요.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor KeyMustBeNonNullable = new(
        id: "SDP0022",
        title: "[Key] parameter cannot be nullable",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': [Key] 를 붙인 파라미터는 nullable 일 수 없습니다. 타입의 ? 를 지우세요.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ComparisonColumnNotFound = new(
        id: "SDP0023",
        title: "Compared column must be a parameter of the same record",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': [{2}] Attribute 가 가리키는 '{3}' 컬럼은 같은 레코드의 파라미터가 아닙니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ComparisonColumnTypeMismatch = new(
        id: "SDP0024",
        title: "Compared columns must have the same type",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': [{2}] Attribute 가 가리키는 '{3}' 컬럼의 '{4}' 타입이 '{1}' 파라미터의 '{5}' 타입과 다릅니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ComparisonColumnNotComparable = new(
        id: "SDP0025",
        title: "Compared column must not be a collection or an ignored parameter",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': [{2}] Attribute 가 가리키는 '{3}' 컬럼은 컬렉션이거나 [Ignore] 가 붙어 있어 비교할 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ComparisonColumnIsSelf = new(
        id: "SDP0026",
        title: "Column cannot be compared with itself",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': [{2}] Attribute 가 자기 자신을 가리킵니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ComparisonDeclaredOnBothColumns = new(
        id: "SDP0027",
        title: "Same comparison is declared on both columns",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': [{2}] Attribute 는 '{3}'의 [{4}] Attribute 와 같은 비교입니다. 한쪽에만 붙이세요.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IntervalColumnNotFound = new(
        id: "SDP0028",
        title: "Interval column must be a parameter of the record",
        messageFormat: "레코드 '{0}'의 [Interval] 이 가리키는 '{1}' 컬럼은 그 레코드의 파라미터가 아니거나 [Ignore] 가 붙어 있습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IntervalColumnTypeNotSupported = new(
        id: "SDP0029",
        title: "Interval start and end must be ordered columns of the same type",
        messageFormat: "레코드 '{0}'의 [Interval]: '{1}' 컬럼('{2}' 타입)과 '{3}' 컬럼('{4}' 타입)은 타입이 같은 숫자, char, 날짜, 시간, enum 컬럼이어야 하고 '{1}' 컬럼은 nullable 일 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IntervalGroupByNotSupported = new(
        id: "SDP0030",
        title: "Interval GroupBy must be a single-value column and cannot be nullable",
        messageFormat: "레코드 '{0}'의 [Interval]: GroupBy 의 '{1}' 컬럼은 단일 값 컬럼이어야 하고 nullable 일 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IntervalInclusiveGapRequiresInteger = new(
        id: "SDP0031",
        title: "EndInclusive with AllowGap = false requires an integer column",
        messageFormat: "레코드 '{0}'의 [Interval]: EndInclusive = true 와 AllowGap = false 는 정수 타입에서만 함께 쓸 수 있습니다 (현재 타입: '{1}')",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IntervalColumnsMustDiffer = new(
        id: "SDP0032",
        title: "Interval start and end must be different columns",
        messageFormat: "레코드 '{0}'의 [Interval] 이 시작과 끝에 같은 '{1}' 컬럼을 씁니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RecordParameterTypeHasNoParameters = new(
        id: "SDP0033",
        title: "Record used as a parameter type must have a parameter without [Ignore]",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': '{2}' 레코드에 [Ignore] 가 아닌 파라미터가 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableSetRecordMustBePartial = new(
        id: "SDP0202",
        title: "TableSet record must be partial",
        messageFormat: "TableSet '{0}' 타입은 partial record 로 선언해야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataTableMustBePartial = new(
        id: "SDP0203",
        title: "Type derived from StaticDataTable must be partial",
        messageFormat: "StaticDataTable 을 상속한 '{0}' 테이블은 partial 로 선언해야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeySwitchConflict = new(
        id: "SDP0204",
        title: "[ForeignKey] and [SwitchForeignKey] cannot coexist",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}'에 [ForeignKey] 와 [SwitchForeignKey] 를 함께 붙일 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyTargetNotFound = new(
        id: "SDP0205",
        title: "Foreign key target TableSet parameter not found",
        messageFormat: "레코드 '{1}'의 파라미터 '{2}': 외래 키 타겟인 '{0}' 파라미터를 TableSet 에서 찾을 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyTargetColumnNotFound = new(
        id: "SDP0206",
        title: "Foreign key target column not found",
        messageFormat: "레코드 '{2}'의 파라미터 '{3}': 외래 키 타겟인 '{0}' 컬럼을 '{1}' 레코드에서 찾을 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyTargetIsSingleColumnCollection = new(
        id: "SDP0207",
        title: "Foreign key target is SingleColumnCollection",
        messageFormat: "레코드 '{2}'의 파라미터 '{3}': '{1}' 레코드의 '{0}' 컬럼은 [SingleColumnCollection] 이라 외래 키 타겟이 될 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyDuplicateConditionValue = new(
        id: "SDP0208",
        title: "SwitchForeignKey duplicate condition value",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': [SwitchForeignKey] 에 중복된 조건이 있습니다 (Column='{2}', Value='{3}')",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionColumnNotFound = new(
        id: "SDP0209",
        title: "SwitchForeignKey condition column not found",
        messageFormat: "레코드 '{1}'의 파라미터 '{2}': [SwitchForeignKey] 의 조건 컬럼인 '{0}' 컬럼을 이 레코드에서 찾을 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionColumnMismatch = new(
        id: "SDP0210",
        title: "SwitchForeignKey condition columns must be identical",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}'에 붙인 [SwitchForeignKey] 는 모두 같은 조건 컬럼을 써야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyColumnTypeMismatch = new(
        id: "SDP0211",
        title: "Foreign key column type does not match target column type",
        messageFormat: "레코드 '{5}'의 파라미터 '{0}': 외래 키의 '{1}' 타입이 타겟인 '{3}' 레코드의 '{2}' 컬럼의 '{4}' 타입과 일치하지 않습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionValueInvalid = new(
        id: "SDP0212",
        title: "SwitchForeignKey condition value never matches the enum condition column at load",
        messageFormat: "레코드 '{0}'의 파라미터 '{4}': [SwitchForeignKey] 의 ConditionValue '{1}' 값은 조건 컬럼 '{2}' (enum '{3}')의 멤버 이름, 숫자 값과 일치하지 않아 로드할 때 어느 조건과도 맞지 않습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableSetParameterMustBeStaticDataTable = new(
        id: "SDP0213",
        title: "TableSet parameter must be a type derived from StaticDataTable",
        messageFormat: "TableSet 파라미터 '{0}'의 '{1}' 타입은 StaticDataTable 을 상속한 타입이어야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyTargetColumnIsCollection = new(
        id: "SDP0214",
        title: "Foreign key target column is a collection type",
        messageFormat: "레코드 '{2}'의 파라미터 '{3}': '{1}' 레코드의 '{0}' 컬럼은 컬렉션 타입이라 외래 키 타겟이 될 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableRecordMustHaveStaticDataRecordAttribute = new(
        id: "SDP0215",
        title: "Table record type must have [StaticDataRecord]",
        messageFormat: "테이블 '{0}'의 레코드인 '{1}' 타입에 [StaticDataRecord] 를 붙여야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableSetMustBeRecordInCurrentCompilation = new(
        id: "SDP0216",
        title: "TableSet must be a record declared in this project",
        messageFormat: "TableSet '{0}' 타입은 이 프로젝트에 선언된 record 여야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableMustBeDeclaredInCurrentCompilation = new(
        id: "SDP0217",
        title: "TableSet parameter table must be declared in this project",
        messageFormat: "TableSet 파라미터 '{0}'의 테이블인 '{1}' 타입은 이 프로젝트에 선언해야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataManagerTypeArgumentMustBeClosed = new(
        id: "SDP0218",
        title: "StaticDataManager type arguments must be closed types",
        messageFormat: "StaticDataManager 를 상속한 '{0}'의 타입 인자가 타입 파라미터('{1}')입니다. 닫힌 타입으로 직접 상속해야 소스가 생성됩니다.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataManagerMustBePartial = new(
        id: "SDP0219",
        title: "Type derived from StaticDataManager must be partial",
        messageFormat: "StaticDataManager 를 상속한 '{0}' 타입은 partial 로 선언해야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyIntegralConditionValueInvalid = new(
        id: "SDP0220",
        title: "SwitchForeignKey condition value never matches the integral condition column at load",
        messageFormat: "레코드 '{0}'의 파라미터 '{4}': [SwitchForeignKey] 의 ConditionValue '{1}' 값은 조건 컬럼 '{2}' (정수 타입 '{3}')의 값으로 읽을 수 없어 로드할 때 어느 조건과도 맞지 않습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyBoolConditionValueInvalid = new(
        id: "SDP0221",
        title: "SwitchForeignKey condition value never matches the bool condition column at load",
        messageFormat: "레코드 '{0}'의 파라미터 '{3}': [SwitchForeignKey] 의 ConditionValue '{1}' 값은 bool 타입으로 읽을 수 없어 로드할 때 '{2}' 조건 컬럼의 어느 값과도 맞지 않습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyCharConditionValueInvalid = new(
        id: "SDP0222",
        title: "SwitchForeignKey condition value never matches the char condition column at load",
        messageFormat: "레코드 '{0}'의 파라미터 '{3}': [SwitchForeignKey] 의 ConditionValue '{1}' 값은 한 글자가 아니라서 로드할 때 char 타입인 '{2}' 조건 컬럼의 어느 값과도 맞지 않습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyGuidConditionValueInvalid = new(
        id: "SDP0223",
        title: "SwitchForeignKey condition value never matches the Guid condition column at load",
        messageFormat: "레코드 '{0}'의 파라미터 '{3}': [SwitchForeignKey] 의 ConditionValue '{1}' 값은 Guid 타입으로 읽을 수 없어 로드할 때 '{2}' 조건 컬럼의 어느 값과도 맞지 않습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionColumnIsCollection = new(
        id: "SDP0224",
        title: "SwitchForeignKey condition column must not be a collection",
        messageFormat: "레코드 '{0}'의 파라미터 '{3}': [SwitchForeignKey] 의 조건 컬럼인 '{1}' 컬럼의 '{2}' 타입은 컬렉션 타입이라 조건으로 쓸 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyEquivalentConditionValue = new(
        id: "SDP0225",
        title: "SwitchForeignKey equivalent condition value",
        messageFormat: "레코드 '{0}'의 파라미터 '{1}': ConditionValue '{3}' 값은 같은 '{2}' 컬럼의 앞선 '{4}' 값과 같은 값이라 중복됩니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionColumnTypeNotSupported = new(
        id: "SDP0227",
        title: "SwitchForeignKey condition column must be a single-value type",
        messageFormat: "레코드 '{0}'의 파라미터 '{3}': [SwitchForeignKey] 의 조건 컬럼인 '{1}' 컬럼의 '{2}' 타입은 단일 값이 아니라서 조건으로 쓸 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SwitchForeignKeyConditionValueNotParsable = new(
        id: "SDP0228",
        title: "SwitchForeignKey condition value cannot be parsed as the condition column type",
        messageFormat: "레코드 '{0}'의 파라미터 '{4}': [SwitchForeignKey] 의 ConditionValue '{1}' 값은 조건 컬럼 '{2}' (타입 '{3}')의 값으로 읽을 수 없어 로드할 때 어느 조건과도 맞지 않습니다. 날짜, 시간은 조건 컬럼의 형식 Attribute 와 같은 형식으로 적으세요.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyInsideTypeBrandingRecord = new(
        id: "SDP0229",
        title: "ForeignKey cannot be used inside a strongly typed wrapper",
        messageFormat: "'{0}' 타입은 강타입 래퍼라서 안쪽 파라미터 '{1}'에 붙인 [{2}] Attribute 는 검사되지 않습니다. '{0}' 타입으로 선언한 파라미터 중 검사가 필요한 곳 앞에 붙이세요.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ForeignKeyOnIgnoredParameter = new(
        id: "SDP0230",
        title: "ForeignKey cannot be used on an ignored parameter",
        messageFormat: "레코드 '{0}'의 [Ignore] 파라미터 '{1}'에 붙인 [{2}] Attribute 는 검사되지 않습니다. 둘 중 하나를 지우세요.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TableSetParameterMustBeNonNullable = new(
        id: "SDP0231",
        title: "TableSet parameter cannot be nullable",
        messageFormat: "TableSet 의 '{0}' 파라미터는 nullable 일 수 없습니다. '{1}' 타입의 ? 를 지우세요.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ViewSetRecordMustBePartial = new(
        id: "SDP0301",
        title: "ViewSet record must be partial",
        messageFormat: "ViewSet '{0}' 타입은 partial record 로 선언해야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ViewSetParameterMustBeNonNullable = new(
        id: "SDP0302",
        title: "ViewSet parameter cannot be nullable",
        messageFormat: "ViewSet 의 '{0}' 파라미터는 nullable 일 수 없습니다. '{1}' 타입의 ? 를 지우세요.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataViewMustBePartial = new(
        id: "SDP0303",
        title: "Type derived from StaticDataView must be partial",
        messageFormat: "StaticDataView 를 상속한 '{0}' 뷰는 partial 로 선언해야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaticDataViewMustHaveTableSetConstructor = new(
        id: "SDP0304",
        title: "Type derived from StaticDataView must have a single constructor accepting TTableSet",
        messageFormat: "StaticDataView 를 상속한 '{0}' 뷰는 '{1}' 타입 하나를 받는 단일 생성자를 가져야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ViewSetParameterMustBeStaticDataView = new(
        id: "SDP0305",
        title: "ViewSet parameter must be a type derived from StaticDataView",
        messageFormat: "ViewSet 파라미터 '{0}'의 '{1}' 타입은 StaticDataView 를 상속한 타입이어야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ViewSetMustBeRecordInCurrentCompilation = new(
        id: "SDP0306",
        title: "ViewSet must be a record declared in this project",
        messageFormat: "ViewSet '{0}' 타입은 이 프로젝트에 선언된 record 여야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private const string ViewSetSharedByDifferentTableSetsDescription =
        "생성되는 Build(TableSet, ILogger)의 시그니처가 TableSet 타입에 묶이므로 ViewSet 하나는 TableSet 하나에만 대응합니다. "
        + "서로 다른 TableSet을 쓰는 StaticDataManager 가 같은 ViewSet을 공유하면 두 번째 Build를 생성할 수 없어 연쇄 컴파일 오류만 남습니다.";

    public static readonly DiagnosticDescriptor ViewSetSharedByDifferentTableSets = new(
        id: "SDP0307",
        title: "ViewSet cannot be shared by StaticDataManagers with different TableSets",
        messageFormat: "ViewSet '{0}' 타입은 서로 다른 TableSet('{1}', '{2}')을 쓰는 StaticDataManager 들이 공유할 수 없습니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: ViewSetSharedByDifferentTableSetsDescription);

    private const string ViewTargetsDifferentTableSetDescription =
        "뷰 팩토리는 뷰가 상속한 StaticDataView<TTableSet>의 TableSet으로 생성되고, "
        + "ViewSet의 Build는 StaticDataManager 의 TableSet으로 호출됩니다. "
        + "둘이 다르면 생성 코드에서 타입 불일치(CS0311)가 나거나 런타임에야 실패하므로 컴파일 시점에 차단합니다.";

    public static readonly DiagnosticDescriptor ViewTargetsDifferentTableSet = new(
        id: "SDP0308",
        title: "View must target the StaticDataManager's TableSet",
        messageFormat: "ViewSet 파라미터 '{0}'의 '{1}' 뷰는 '{2}' TableSet 을 대상으로 하지만, StaticDataManager 의 TableSet 은 '{3}' 타입입니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: ViewTargetsDifferentTableSetDescription);

    public static readonly DiagnosticDescriptor ViewMustBeDeclaredInCurrentCompilation = new(
        id: "SDP0309",
        title: "ViewSet parameter view must be declared in this project",
        messageFormat: "ViewSet 파라미터 '{0}'의 뷰인 '{1}' 타입은 이 프로젝트에 선언해야 합니다",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}

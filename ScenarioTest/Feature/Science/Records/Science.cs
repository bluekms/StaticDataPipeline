using Sdp.Attributes;

namespace ScenarioTest.Records.Science;

public enum ElementCategory
{
    Nonmetal,
    NobleGas,
    AlkaliMetal,
    AlkalineEarthMetal,
    TransitionMetal,
    Lanthanide,
    PostTransitionMetal,
    Metalloid,
    Halogen,
}

public sealed record MassNumberRange(
    short Lightest,

    [GreaterThanOrEqual(nameof(Lightest))]
    short Heaviest); // 중첩 record 안의 GreaterThanOrEqual

// 주기율표. 시트 하나뿐인 Excel 파일을 시작 셀 옵션 없이(A1) 따로 추출하는 경로의 입력이다.
[StaticDataRecord("Science", "Elements")]
public sealed partial record ElementRecord(
    [Key] [Range(1, 118)] byte Number,
    [RegularExpression(@"^[A-Z][a-z]{0,2}$")] string Symbol,
    string Name,
    double AtomicMass,
    [NullString("N/A")] double? Density,
    [NullString("N/A")] float? Electronegativity,
    [NullString("N/A")] decimal? MeltingPointK,

    [NullString("N/A")]
    [GreaterThan(nameof(MeltingPointK))]
    decimal? BoilingPointK, // 같은 값을 받지 않는 비교(GreaterThan)의 입력. 녹는점과 같아도 오류다

    [NullString("")] [Range(1, 18)] byte? Group,

    [NullString("")]
    [GreaterThanOrEqual(nameof(MinOxidation))]
    [LessThanOrEqual(nameof(MaxOxidation))]
    sbyte? CommonOxidation, // 한 컬럼에 Greater 쪽과 Less 쪽 비교를 함께 붙인 경우

    [NullString("")] sbyte? MinOxidation,
    [NullString("")] sbyte? MaxOxidation,
    [NullString("고대")] short? DiscoveredYear,
    ElementCategory Category,
    MassNumberRange Isotopes);

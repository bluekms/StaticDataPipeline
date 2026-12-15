using System.Collections.Immutable;
using ScenarioTest.Records.School;
using Sdp.Table;

namespace ScenarioTest.Tables;

public partial class ClubTable(ImmutableArray<ClubRecord> records)
    : StaticDataTable<ClubRecord>(records);

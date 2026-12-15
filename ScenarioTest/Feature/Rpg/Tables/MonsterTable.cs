using System.Collections.Immutable;
using ScenarioTest.Records.Rpg;
using Sdp.Table;

namespace ScenarioTest.Tables;

public partial class MonsterTable(ImmutableArray<MonsterRecord> records)
    : StaticDataTable<MonsterRecord>(records);

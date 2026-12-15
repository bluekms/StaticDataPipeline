using System.Collections.Immutable;
using ScenarioTest.Records.Rpg;
using Sdp.Table;

namespace ScenarioTest.Tables;

public partial class SkillTable(ImmutableArray<SkillRecord> records)
    : StaticDataTable<SkillRecord>(records);

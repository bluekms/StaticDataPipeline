using System.Collections.Immutable;
using ScenarioTest.Records.Rpg;
using Sdp.Table;

namespace ScenarioTest.Tables;

public partial class EventPeriodServerTable(ImmutableArray<EventPeriodServerRecord> records)
    : StaticDataTable<EventPeriodServerRecord>(records);

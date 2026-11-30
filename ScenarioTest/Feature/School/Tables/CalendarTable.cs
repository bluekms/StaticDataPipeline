using System.Collections.Immutable;
using ScenarioTest.Records.School;
using Sdp.Table;

namespace ScenarioTest.Tables;

public sealed partial class CalendarTable(ImmutableArray<CalendarRecord> records)
    : StaticDataTable<CalendarRecord>(records);

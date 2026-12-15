using System.Collections.Immutable;
using ScenarioTest.Records.School;
using Sdp.Table;

namespace ScenarioTest.Tables;

public partial class TeacherTable(ImmutableArray<TeacherRecord> records)
    : StaticDataTable<TeacherRecord>(records);

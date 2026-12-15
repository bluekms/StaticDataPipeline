using System.Collections.Immutable;
using ScenarioTest.Records.School;
using Sdp.Table;

namespace ScenarioTest.Tables;

public partial class BookTable(ImmutableArray<BookRecord> records)
    : StaticDataTable<BookRecord>(records);

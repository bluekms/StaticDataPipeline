using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.Logging;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.SourceGeneratorTests;

public class DeclarationDiagnosticsTests(ITestOutputHelper testOutputHelper)
{
    // language=C#
    private const string Header =
        """
        using System;
        using Microsoft.Extensions.Logging;
        using Sdp.Attributes;
        using Sdp.Manager;
        using Sdp.Table;
        using System.Collections.Frozen;
        using System.Collections.Immutable;

        namespace Test;

        public enum Grade
        {
            Low,
            High,
        }

        public sealed partial record Pair(int Left, int Right);

        [StaticDataRecord("Target", "S")]
        public sealed partial record TargetRec(
            int Id,
            [Length(2)] ImmutableArray<int> Slots,
            [SingleColumnCollection(",")] ImmutableArray<string> Tags);

        public partial class TargetTable(ImmutableArray<TargetRec> records)
            : StaticDataTable<TargetRec>(records);

        """;

    private const string ConsumerHead =
        "[StaticDataRecord(\"Consumer\", \"S\")] public sealed partial record ConsumerRec(int Id, ";

    // language=C#
    private const string ConsumerTail =
        """

        public partial class ConsumerTable(ImmutableArray<ConsumerRec> records)
            : StaticDataTable<ConsumerRec>(records);

        public partial class GenManager(ILogger logger)
            : StaticDataManager<GenManager.TableSet>(logger)
        {
            public sealed partial record TableSet(TargetTable Target, ConsumerTable Consumer);
        }
        """;

    [Theory]
    [InlineData("SDP0009", "public sealed partial record Item([Key] int Id); [StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id, [SingleColumnCollection(\",\")] FrozenDictionary<int, Item> Items);")]
    [InlineData("SDP0011", "[StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id, [Range(\"1\", \"9\")] int Level);")]
    public void Record_declaration_mistakes_are_reported(string diagnosticId, string source)
    {
        var logger = CreateLogger();

        AssertReportedAsError(Header + source, diagnosticId);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("SDP0202", "public partial class GenManager(ILogger logger) : StaticDataManager<GenManager.TableSet>(logger) { public sealed record TableSet(TargetTable Target); }")]
    [InlineData("SDP0203", "[StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id); public class FooTable(ImmutableArray<Foo> records) : StaticDataTable<Foo>(records); public partial class GenManager(ILogger logger) : StaticDataManager<GenManager.TableSet>(logger) { public sealed partial record TableSet(FooTable Foo); }")]
    [InlineData("SDP0232", "[StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id); public abstract class SharedTable<TRecord>(ImmutableArray<TRecord> records) : StaticDataTable<TRecord>(records); public partial class FooTable(ImmutableArray<Foo> records) : SharedTable<Foo>(records);")]
    [InlineData("SDP0232", "[StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id); public partial class FooTableBase(ImmutableArray<Foo> records) : StaticDataTable<Foo>(records); public partial class FooTable(ImmutableArray<Foo> records) : FooTableBase(records);")]
    [InlineData("SDP0215", "public sealed partial record Plain(int Id); public partial class PlainTable(ImmutableArray<Plain> records) : StaticDataTable<Plain>(records); public partial class GenManager(ILogger logger) : StaticDataManager<GenManager.TableSet>(logger) { public sealed partial record TableSet(PlainTable Plain); }")]
    [InlineData("SDP0216", "public sealed partial class SetClass(TargetTable target) { public TargetTable Target { get; } = target; } public partial class GenManager(ILogger logger) : StaticDataManager<SetClass>(logger);")]
    public void TableSet_and_table_declaration_mistakes_are_reported(string diagnosticId, string source)
    {
        var logger = CreateLogger();

        AssertReportedAsError(Header + source, diagnosticId);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("SDP0220", "int Kind, [SwitchForeignKey(\"Kind\", \"abc\", \"Target\", \"Id\")] int RefId")]
    public void Foreign_key_declaration_mistakes_are_reported(string diagnosticId, string parameters)
    {
        var logger = CreateLogger();
        var source = ConsumerHead + parameters + ");" + ConsumerTail;

        AssertReportedAsError(Header + source, diagnosticId);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Reports_SDP0217_when_a_TableSet_table_is_declared_in_another_assembly()
    {
        var logger = CreateLogger();

        // language=C#
        const string librarySource = """
            using System.Collections.Immutable;
            using Sdp.Attributes;
            using Sdp.Table;

            namespace External;

            [StaticDataRecord("Ext", "S")]
            public sealed partial record ExternalRec(int Id);

            public class ExternalTable(ImmutableArray<ExternalRec> records)
                : StaticDataTable<ExternalRec>(records);
            """;

        // language=C#
        const string source = """
            public partial class GenManager(ILogger logger)
                : StaticDataManager<GenManager.TableSet>(logger)
            {
                public sealed partial record TableSet(External.ExternalTable Ext);
            }
            """;

        var library = SourceGeneratorTestHelper.CompileLibrary(librarySource, "ExternalTables");
        var result = SourceGeneratorTestHelper.RunWithFinal(Header + source, LanguageVersion.Latest, [library]).Run;
        var diagnostics = result.Results.SelectMany(r => r.Diagnostics).ToList();

        Assert.Contains(diagnostics, d => d.Id == "SDP0217" && d.Severity == DiagnosticSeverity.Error);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("SDP0004", "[StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id, Uri A, Uri B);", "레코드 'Test.Foo'의 파라미터 'A' (System.Uri), 'B' (System.Uri): CSV 매퍼가 이 타입이나 구성을 지원하지 않습니다")]
    [InlineData("SDP0006", "[StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo { public int Id { get; init; } }", "'Test.Foo' 타입에는 기본 생성자를 선언해야 합니다")]
    [InlineData("SDP0010", "[StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id, [Range(0, 300)] byte Level);", "레코드 'Test.Foo'의 파라미터 'Level': [Range] 의 경계(0, 300)를 'byte' 타입의 값으로 읽을 수 없거나 그 타입의 범위를 벗어납니다")]
    [InlineData("SDP0010", "[StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id, [Range(\"AB\", \"E\")] char Rank);", "레코드 'Test.Foo'의 파라미터 'Rank': [Range] 의 경계('AB', 'E')를 'char' 타입의 값으로 읽을 수 없거나 그 타입의 범위를 벗어납니다")]
    [InlineData("SDP0010", "[StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id, [Range(null, \"5\")] long Level);", "레코드 'Test.Foo'의 파라미터 'Level': [Range] 의 경계(null, '5')를 'long' 타입의 값으로 읽을 수 없거나 그 타입의 범위를 벗어납니다")]
    [InlineData("SDP0010", "[StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id, [Range(\"A\", null)] char Rank);", "레코드 'Test.Foo'의 파라미터 'Rank': [Range] 의 경계('A', null)를 'char' 타입의 값으로 읽을 수 없거나 그 타입의 범위를 벗어납니다")]
    [InlineData("SDP0011", "[StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id, [Range(\"1\", \"9\")] int Level);", "레코드 'Test.Foo'의 파라미터 'Level'의 [Range] 는 문자열 형태 대신 숫자 형태로 작성하세요: [Range(1, 9)]")]
    [InlineData("SDP0021", "public sealed partial record ItemId(int? Value); [StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id, [NullString(\"\")] ItemId? Giver);", "레코드 'Test.Foo'의 파라미터 'Giver': 'Test.ItemId' 타입은 강타입 래퍼인데 안쪽 파라미터 'Value'의 타입이 nullable 입니다. 안쪽의 ? 를 지우고, 값이 없을 수 있는 자리는 'Test.ItemId?' 타입으로 선언하고 [NullString] 을 붙이세요.")]
    [InlineData("SDP0016", "[StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id, [Range(1, 9)] string Name);", "레코드 'Test.Foo'의 파라미터 'Name': 'string' 타입에는 [Range] Attribute 를 붙일 수 없습니다")]
    [InlineData("SDP0018", "public sealed partial record Item([Key] string Id); [StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id, [Length(2)] FrozenDictionary<int, Item> Items);", "레코드 'Test.Foo'의 파라미터 'Items': FrozenDictionary 의 키인 'int' 타입은 값 레코드 'Test.Item'의 [Key] 파라미터 'Id'의 'string' 타입과 일치해야 합니다")]
    [InlineData("SDP0033", "public sealed partial record Slot; [StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id, Slot Slot);", "레코드 'Test.Foo'의 파라미터 'Slot': 'Test.Slot' 레코드에 [Ignore] 가 아닌 파라미터가 없습니다")]
    [InlineData("SDP0302", "public partial class SomeView(GenManager.TableSet tables) : Sdp.View.StaticDataView<GenManager.TableSet>(tables); public partial class GenManager(ILogger logger) : StaticDataManager<GenManager.TableSet, GenManager.ViewSet>(logger) { public sealed partial record TableSet(TargetTable Target); public sealed partial record ViewSet(SomeView? V); }", "ViewSet 의 'V' 파라미터는 nullable 일 수 없습니다. 'Test.SomeView?' 타입의 ? 를 지우세요.")]
    [InlineData("SDP0231", "public partial class GenManager(ILogger logger) : StaticDataManager<GenManager.TableSet>(logger) { public sealed partial record TableSet(TargetTable? Target); }", "TableSet 의 'Target' 파라미터는 nullable 일 수 없습니다. 'Test.TargetTable?' 타입의 ? 를 지우세요.")]
    [InlineData("SDP0232", "[StaticDataRecord(\"F\", \"S\")] public sealed partial record Foo(int Id); public abstract class SharedTable<TRecord>(ImmutableArray<TRecord> records) : StaticDataTable<TRecord>(records); public partial class FooTable(ImmutableArray<Foo> records) : SharedTable<Foo>(records);", "'Test.FooTable' 테이블은 StaticDataTable 을 직접 상속해야 합니다. 'Test.SharedTable<Test.Foo>' 타입을 거쳐 상속할 수 없습니다.")]
    public void Messages_name_what_to_fix(string diagnosticId, string source, string expectedMessage)
    {
        var logger = CreateLogger();

        AssertMessage(Header + source, diagnosticId, expectedMessage);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("SDP0208", "int Kind, [SwitchForeignKey(\"Kind\", \"1\", \"Target\", \"Id\")][SwitchForeignKey(\"Kind\", \"1\", \"Target\", \"Id\")] int RefId", "레코드 'Test.ConsumerRec'의 파라미터 'RefId': [SwitchForeignKey] 에 중복된 조건이 있습니다 (Column='Kind', Value='1')")]
    [InlineData("SDP0205", "int Kind, [ForeignKey(\"Missing\", \"Id\")] int RefId", "레코드 'Test.ConsumerRec'의 파라미터 'RefId': 외래 키 타겟인 'Missing' 파라미터를 TableSet 에서 찾을 수 없습니다")]
    [InlineData("SDP0206", "int Kind, [ForeignKey(\"Target\", \"Missing\")] int RefId", "레코드 'Test.ConsumerRec'의 파라미터 'RefId': 외래 키 타겟인 'Missing' 컬럼을 'Test.TargetRec' 레코드에서 찾을 수 없습니다")]
    [InlineData("SDP0209", "int Kind, [SwitchForeignKey(\"Missing\", \"1\", \"Target\", \"Id\")] int RefId", "레코드 'Test.ConsumerRec'의 파라미터 'RefId': [SwitchForeignKey] 의 조건 컬럼인 'Missing' 컬럼을 이 레코드에서 찾을 수 없습니다")]
    [InlineData("SDP0211", "int Kind, [ForeignKey(\"Target\", \"Id\")] long RefId", "레코드 'Test.ConsumerRec'의 파라미터 'RefId': 외래 키의 'long' 타입이 타겟인 'Test.TargetRec' 레코드의 'Id' 컬럼의 'int' 타입과 일치하지 않습니다")]
    [InlineData("SDP0214", "int Kind, [ForeignKey(\"Target\", \"Slots\")] int RefId", "레코드 'Test.ConsumerRec'의 파라미터 'RefId': 'Test.TargetRec' 레코드의 'Slots' 컬럼은 컬렉션 타입이라 외래 키 타겟이 될 수 없습니다")]
    [InlineData("SDP0220", "int Kind, [SwitchForeignKey(\"Kind\", \"abc\", \"Target\", \"Id\")] int RefId", "레코드 'Test.ConsumerRec'의 파라미터 'RefId': [SwitchForeignKey] 의 ConditionValue 'abc' 값은 'Kind' 조건 컬럼('int' 정수 타입)의 값으로 읽을 수 없어 로드할 때 어느 조건과도 맞지 않습니다")]
    [InlineData("SDP0207", "int Kind, [ForeignKey(\"Target\", \"Tags\")] string RefId", "레코드 'Test.ConsumerRec'의 파라미터 'RefId': 'Test.TargetRec' 레코드의 'Tags' 컬럼은 [SingleColumnCollection] 이라 외래 키 타겟이 될 수 없습니다")]
    [InlineData("SDP0212", "Grade Kind, [SwitchForeignKey(\"Kind\", \"Zzz\", \"Target\", \"Id\")] int RefId", "레코드 'Test.ConsumerRec'의 파라미터 'RefId': [SwitchForeignKey] 의 ConditionValue 'Zzz' 값은 'Kind' 조건 컬럼('Test.Grade' enum)의 멤버 이름이나 숫자 값과 일치하지 않아 로드할 때 어느 조건과도 맞지 않습니다")]
    [InlineData("SDP0221", "bool Kind, [SwitchForeignKey(\"Kind\", \"yes\", \"Target\", \"Id\")] int RefId", "레코드 'Test.ConsumerRec'의 파라미터 'RefId': [SwitchForeignKey] 의 ConditionValue 'yes' 값은 bool 타입으로 읽을 수 없어 로드할 때 'Kind' 조건 컬럼의 어느 값과도 맞지 않습니다")]
    [InlineData("SDP0222", "char Kind, [SwitchForeignKey(\"Kind\", \"AB\", \"Target\", \"Id\")] int RefId", "레코드 'Test.ConsumerRec'의 파라미터 'RefId': [SwitchForeignKey] 의 ConditionValue 'AB' 값은 한 글자가 아니라서 로드할 때 char 타입인 'Kind' 조건 컬럼의 어느 값과도 맞지 않습니다")]
    [InlineData("SDP0223", "Guid Kind, [SwitchForeignKey(\"Kind\", \"not-a-guid\", \"Target\", \"Id\")] int RefId", "레코드 'Test.ConsumerRec'의 파라미터 'RefId': [SwitchForeignKey] 의 ConditionValue 'not-a-guid' 값은 Guid 타입으로 읽을 수 없어 로드할 때 'Kind' 조건 컬럼의 어느 값과도 맞지 않습니다")]
    [InlineData("SDP0224", "[Length(2)] ImmutableArray<int> Kind, [SwitchForeignKey(\"Kind\", \"1\", \"Target\", \"Id\")] int RefId", "레코드 'Test.ConsumerRec'의 파라미터 'RefId': [SwitchForeignKey] 의 조건 컬럼인 'Kind' 컬럼의 'System.Collections.Immutable.ImmutableArray<int>' 타입은 컬렉션 타입이라 조건으로 쓸 수 없습니다")]
    [InlineData("SDP0227", "Pair Kind, [SwitchForeignKey(\"Kind\", \"1\", \"Target\", \"Id\")] int RefId", "레코드 'Test.ConsumerRec'의 파라미터 'RefId': [SwitchForeignKey] 의 조건 컬럼인 'Kind' 컬럼의 'Test.Pair' 타입은 단일 값이 아니라서 조건으로 쓸 수 없습니다")]
    [InlineData("SDP0228", "float Kind, [SwitchForeignKey(\"Kind\", \"1,5x\", \"Target\", \"Id\")] int RefId", "레코드 'Test.ConsumerRec'의 파라미터 'RefId': [SwitchForeignKey] 의 ConditionValue '1,5x' 값은 'Kind' 조건 컬럼('float' 타입)의 값으로 읽을 수 없어 로드할 때 어느 조건과도 맞지 않습니다. 날짜, 시간은 조건 컬럼의 형식 Attribute 와 같은 형식으로 적으세요.")]
    [InlineData("SDP0230", "int Kind, [Ignore][SwitchForeignKey(\"Kind\", \"1\", \"Target\", \"Id\")] int RefId", "레코드 'Test.ConsumerRec'의 [Ignore] 파라미터 'RefId'에 붙인 [SwitchForeignKey] Attribute 는 검사되지 않습니다. 둘 중 하나를 지우세요.")]
    public void Foreign_key_messages_name_what_to_fix(string diagnosticId, string parameters, string expectedMessage)
    {
        var logger = CreateLogger();
        var source = ConsumerHead + parameters + ");" + ConsumerTail;

        AssertMessage(Header + source, diagnosticId, expectedMessage);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Reports_SDP0232_only_on_the_table_that_derives_through_another_class()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            [StaticDataRecord("F", "S")]
            public sealed partial record Foo([Key] int Id);

            public abstract class SharedTable<TRecord>(ImmutableArray<TRecord> records) : StaticDataTable<TRecord>(records);

            public partial class ViaSharedTable(ImmutableArray<Foo> records) : SharedTable<Foo>(records);

            public partial class PlainTable(ImmutableArray<Foo> records) : StaticDataTable<Foo>(records);
            """;

        var results = SourceGeneratorTestHelper.Run(Header + source).Results;
        var reported = results
            .SelectMany(r => r.Diagnostics)
            .Where(d => d.Id == "SDP0232")
            .ToList();
        var generatedHintNames = results
            .SelectMany(r => r.GeneratedSources)
            .Select(s => s.HintName)
            .ToList();

        var diagnostic = Assert.Single(reported);
        Assert.Contains("'Test.ViaSharedTable'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains(generatedHintNames, name => name.Contains("PlainTable.TableFactory", StringComparison.Ordinal));
        Assert.DoesNotContain(generatedHintNames, name => name.Contains("ViaSharedTable", StringComparison.Ordinal));
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Does_not_generate_a_TableSet_loader_when_a_table_derives_through_another_class()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            [StaticDataRecord("F", "S")]
            public sealed partial record Foo([Key] int Id);

            public abstract class SharedTable<TRecord>(ImmutableArray<TRecord> records) : StaticDataTable<TRecord>(records);

            public partial class ViaSharedTable(ImmutableArray<Foo> records) : SharedTable<Foo>(records);

            public partial class GenManager(ILogger logger) : StaticDataManager<GenManager.TableSet>(logger)
            {
                public sealed partial record TableSet(ViaSharedTable Foo);
            }
            """;

        var results = SourceGeneratorTestHelper.Run(Header + source).Results;
        var reportedIds = results
            .SelectMany(r => r.Diagnostics)
            .Select(d => d.Id)
            .ToList();
        var generatedHintNames = results
            .SelectMany(r => r.GeneratedSources)
            .Select(s => s.HintName)
            .ToList();

        Assert.Contains("SDP0232", reportedIds);
        Assert.DoesNotContain(generatedHintNames, name => name.Contains("TableSetLoader", StringComparison.Ordinal));
        Assert.Empty(logger.Logs);
    }

    private static void AssertMessage(string source, string diagnosticId, string expectedMessage)
    {
        var messages = SourceGeneratorTestHelper.Run(source)
            .Results
            .SelectMany(r => r.Diagnostics)
            .Where(d => d.Id == diagnosticId)
            .Select(d => d.GetMessage(CultureInfo.GetCultureInfo("ko")))
            .ToList();

        Assert.Contains(expectedMessage, messages);
    }

    private static void AssertReportedAsError(string source, string diagnosticId)
    {
        var diagnostics = SourceGeneratorTestHelper.Run(source)
            .Results
            .SelectMany(r => r.Diagnostics)
            .ToList();
        var reported = string.Join(", ", diagnostics.Select(d => d.Id));

        Assert.True(diagnostics.Any(d => d.Id == diagnosticId && d.Severity == DiagnosticSeverity.Error), FormattableString.Invariant(
            $"{diagnosticId} 가 Error 로 나오지 않았다. 나온 진단: {reported}"));
    }

    private TestOutputLogger<DeclarationDiagnosticsTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        var logger = factory.CreateLogger<DeclarationDiagnosticsTests>() as TestOutputLogger<DeclarationDiagnosticsTests>;
        if (logger is null)
        {
            throw new InvalidOperationException("로거를 만들지 못했다.");
        }

        return logger;
    }
}

using System.Globalization;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Resources;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata;

public sealed class CompatibilityContext
{
    private enum CollectMode
    {
        None,
        KeyOnly,
    }

    private CompatibilityContext(
        MetadataCatalogs metadataCatalogs,
        IReadOnlyList<CellData> cells,
        CollectMode collectMode,
        int startPosition = 0,
        string pathPrefix = "",
        List<Exception>? errors = null)
    {
        MetadataCatalogs = metadataCatalogs;
        Cells = cells;
        this.collectMode = collectMode;
        Position = startPosition;
        PathPrefix = pathPrefix;
        Errors = errors;
    }

    public static CompatibilityContext CreateNoCollect(
        MetadataCatalogs metadataCatalogs,
        IReadOnlyList<CellData> cells,
        int startPosition = 0,
        string pathPrefix = "",
        List<Exception>? errors = null)
        => new(metadataCatalogs, cells, CollectMode.None, startPosition, pathPrefix, errors);

    public static CompatibilityContext CreateCollectKey(
        MetadataCatalogs metadataCatalogs,
        IReadOnlyList<CellData> cells,
        int startPosition = 0,
        string pathPrefix = "",
        List<Exception>? errors = null)
        => new(metadataCatalogs, cells, CollectMode.KeyOnly, startPosition, pathPrefix, errors);

    public MetadataCatalogs MetadataCatalogs { get; }
    public RecordSchemaCatalog RecordSchemaCatalog => MetadataCatalogs.RecordSchemaCatalog;

    public IReadOnlyList<CellData> Cells { get; }

    // null 이 아니면 셀 오류를 던지지 않고 여기에 모은 뒤 다음 셀을 이어서 검사한다.
    public List<Exception>? Errors { get; }

    public int Position { get; private set; }

    public string PathPrefix { get; private set; }

    // 강타입 래퍼의 값을 검사하는 동안 그 래퍼를 쓴 컬럼의 Attribute 다. 래퍼의 값은 [Key], 외래 키를 이 목록에서 본다.
    public IReadOnlyList<AttributeInfo>? SingleValueRecordAttributeList { get; set; }

    public string EnterPath(string segment)
    {
        var previous = PathPrefix;
        PathPrefix = previous + segment;

        return previous;
    }

    public void RestorePath(string previous)
    {
        PathPrefix = previous;
    }

    private readonly CollectMode collectMode;
    private readonly List<KeyCandidate> duplicateCandidates = new();
    private readonly List<object?> keyScopeComponents = new();
    private readonly List<CellData> keyScopeCells = new();
    private readonly Dictionary<string, ParsedCell> parsedCellsByHeader = new(StringComparer.Ordinal);
    private bool isKeyScope;
    private int keyScopeErrorCount;
    private CellData? lastConsumedCell;

    public sealed record ParsedCell(CellData Cell, object? Value);

    private sealed record KeyCandidate(object? Key, IReadOnlyList<CellData> Cells);

    public CellData Current => Cells[Position];

    public ParsedCell? FindParsedCell(string header)
    {
        parsedCellsByHeader.TryGetValue(header, out var parsedCell);

        return parsedCell;
    }

    public string? PeekHeader(int offset = 0)
    {
        var index = Position + offset;

        return index < Cells.Count ? Cells[index].Header : null;
    }

    public CellData Consume()
    {
        if (Position >= Cells.Count)
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.StartIndexOutOfRange,
                Position));
        }

        lastConsumedCell = Cells[Position++];

        return lastConsumedCell;
    }

    public void Collect(object? key)
    {
        Collect(key, key);
    }

    public void Collect(object? value, object? duplicateKey)
    {
        RememberParsedCell(value);
        CollectKeyComponent(duplicateKey);
    }

    private void RememberParsedCell(object? value)
    {
        if (lastConsumedCell?.Header is { } header)
        {
            parsedCellsByHeader[header] = new ParsedCell(lastConsumedCell, value);
        }
    }

    private void CollectKeyComponent(object? key)
    {
        if (collectMode is CollectMode.None)
        {
            return;
        }

        if (collectMode is CollectMode.KeyOnly)
        {
            if (isKeyScope)
            {
                keyScopeComponents.Add(key);
                if (lastConsumedCell is not null)
                {
                    keyScopeCells.Add(lastConsumedCell);
                }
            }

            return;
        }

        throw new InvalidOperationException(Messages.UnreachableCodeInCollect);
    }

    public void ValidateNoDuplicates()
    {
        if (collectMode is CollectMode.None)
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.CannotValidateDuplicatesInNoneMode,
                this));
        }

        var duplicatedGroups = duplicateCandidates
            .GroupBy(x => x.Key)
            .Where(x => x.Count() > 1)
            .ToList();
        if (duplicatedGroups.Count > 0)
        {
            var addresses = duplicatedGroups
                .SelectMany(x => x)
                .SelectMany(x => x.Cells)
                .Select(x => x.Address);

            // 적은 글자가 달라도 같은 값으로 읽은 원소는 적은 글자를 모두 보인다.
            var values = duplicatedGroups
                .SelectMany(x => x
                    .Select(candidate => string.Join(", ", candidate.Cells.Select(cell => cell.Value)))
                    .Distinct())
                .Select(x => "'" + x + "'");
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.DuplicateValuesInArgument,
                string.Join(", ", addresses),
                string.Join(", ", values)));
        }
    }

    public void ConsumeNull()
    {
        lastConsumedCell = Position < Cells.Count ? Cells[Position] : null;
        Position++;
        Collect(null);
    }

    public void Skip(int count = 1)
    {
        Position += count;
    }

    // 한 파라미터의 셀은 헤더가 header 와 같거나 header 뒤에 '.' 이나 '[' 가 이어진다.
    // 단일 값 레코드의 값처럼 그런 헤더가 없으면 위치를 옮기지 않는다.
    public void MoveToEndOfColumn(int startPosition, string header)
    {
        var count = 0;
        while (startPosition + count < Cells.Count)
        {
            var cellHeader = Cells[startPosition + count].Header ?? string.Empty;
            var isCellOfColumn = cellHeader == header
                || cellHeader.StartsWith(header + ".", StringComparison.Ordinal)
                || cellHeader.StartsWith(header + "[", StringComparison.Ordinal);
            if (!isCellOfColumn)
            {
                break;
            }

            count++;
        }

        if (count > 0)
        {
            Position = startPosition + count;
        }
    }

    public void BeginKeyScope()
    {
        if (collectMode is not CollectMode.KeyOnly)
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.BeginKeyScopeOnlyInKeyOnlyMode,
                this));
        }

        if (isKeyScope)
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.NestedKeyScopesNotAllowed,
                this));
        }

        isKeyScope = true;
        keyScopeErrorCount = Errors?.Count ?? 0;
        keyScopeComponents.Clear();
        keyScopeCells.Clear();
    }

    public void EndKeyScope()
    {
        if (collectMode is not CollectMode.KeyOnly)
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.EndKeyScopeOnlyInKeyOnlyMode,
                this));
        }

        if (!isKeyScope)
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.EndKeyScopeWithoutBeginKeyScope,
                this));
        }

        // 오류가 난 원소는 중복 검사에 넣지 않는다.
        if (Errors is not null && Errors.Count > keyScopeErrorCount)
        {
            keyScopeComponents.Clear();
            keyScopeCells.Clear();
            isKeyScope = false;

            return;
        }

        if (keyScopeComponents.Count == 0)
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.NoComponentsInKeyScope,
                this));
        }

        object? keyObject;

        if (keyScopeComponents.Count == 1)
        {
            keyObject = keyScopeComponents[0];
        }
        else
        {
            keyObject = new RecordKey(keyScopeComponents.ToArray());
        }

        duplicateCandidates.Add(new KeyCandidate(keyObject, keyScopeCells.ToList()));
        keyScopeComponents.Clear();
        keyScopeCells.Clear();
        isKeyScope = false;
    }

    public override string ToString()
    {
        return $"CompatibilityContext[{string.Join(", ", Cells)}]";
    }

    private sealed class RecordKey(object?[] values)
    {
        private readonly object?[] values = values;

        public override bool Equals(object? obj)
        {
            if (obj is not RecordKey other)
            {
                return false;
            }

            if (values.Length != other.values.Length)
            {
                return false;
            }

            for (var i = 0; i < values.Length; i++)
            {
                if (!Equals(values[i], other.values[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public override int GetHashCode()
        {
            var hash = default(HashCode);

            for (var i = 0; i < values.Length; i++)
            {
                hash.Add(values[i]);
            }

            return hash.ToHashCode();
        }

        public override string ToString()
        {
            return $"({string.Join(", ", values.Select(v => v?.ToString() ?? "null"))})";
        }
    }
}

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
        string pathPrefix = "")
    {
        MetadataCatalogs = metadataCatalogs;
        Cells = cells;
        this.collectMode = collectMode;
        Position = startPosition;
        PathPrefix = pathPrefix;
    }

    public static CompatibilityContext CreateNoCollect(
        MetadataCatalogs metadataCatalogs,
        IReadOnlyList<CellData> cells,
        int startPosition = 0,
        string pathPrefix = "")
        => new(metadataCatalogs, cells, CollectMode.None, startPosition, pathPrefix);

    public static CompatibilityContext CreateCollectKey(
        MetadataCatalogs metadataCatalogs,
        IReadOnlyList<CellData> cells,
        int startPosition = 0,
        string pathPrefix = "")
        => new(metadataCatalogs, cells, CollectMode.KeyOnly, startPosition, pathPrefix);

    public MetadataCatalogs MetadataCatalogs { get; }
    public RecordSchemaCatalog RecordSchemaCatalog => MetadataCatalogs.RecordSchemaCatalog;

    public IReadOnlyList<CellData> Cells { get; }

    public int Position { get; private set; }

    public string PathPrefix { get; private set; }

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
        RememberParsedCell(key);
        CollectKeyComponent(key);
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
            var values = duplicatedGroups
                .Select(x => x.First().Cells.Select(cell => cell.Value))
                .Select(x => "'" + string.Join(", ", x) + "'");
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

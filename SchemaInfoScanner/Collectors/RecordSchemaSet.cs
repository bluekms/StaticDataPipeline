using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.TypedParameterSchemaFactories;
using Sdp.Attributes;

namespace SchemaInfoScanner.Collectors;

public sealed class RecordSchemaSet
{
    private readonly Dictionary<RecordName, INamedTypeSymbol> recordNamedTypeSymbolDictionary = [];
    private readonly Dictionary<RecordName, List<AttributeInfo>> recordAttributeDictionary = [];
    private readonly Dictionary<RecordName, List<ParameterSchemaBase>> recordParameterSchemaDictionary = [];

    public int Count => recordAttributeDictionary.Count;

    public IReadOnlyList<RecordName> RecordNames => recordAttributeDictionary.Keys.ToList();

    public RecordSchemaSet(RecordSchemaLoader.Result loadResult, ILogger logger)
    {
        try
        {
            Collect(loadResult, logger);
        }
        catch (NotSupportedException e)
        {
            logger.LogError(e.Message);
            throw;
        }
        catch (Exception e)
        {
            logger.LogError(e, e.Message);
            throw;
        }
    }

    public RecordSchemaSet(IReadOnlyList<RecordSchemaLoader.Result> loadResults, ILogger logger)
    {
        var errorCount = 0;
        foreach (var loadResult in loadResults)
        {
            try
            {
                Collect(loadResult, logger);
            }
            catch (NotSupportedException e)
            {
                ++errorCount;
                logger.LogError(e.Message);
            }
            catch (Exception e)
            {
                ++errorCount;
                logger.LogError(e, e.Message);
            }
        }

        if (errorCount > 0)
        {
            throw new AggregateException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.ExceptionCountWhileCollecting,
                errorCount));
        }
    }

    private void Collect(RecordSchemaLoader.Result loadResult, ILogger logger)
    {
        var result = Parse(loadResult);

        foreach (var (recordName, namedTypeSymbol) in result.RecordNamedTypeSymbolCollector)
        {
            recordNamedTypeSymbolDictionary.Add(recordName, namedTypeSymbol);
        }

        foreach (var (recordName, recordAttributes) in result.RecordAttributeCollector)
        {
            recordAttributeDictionary.Add(recordName, recordAttributes.ToList());
        }

        var context = new SchemaFactoryContext(loadResult.SemanticModel);
        foreach (var parameterName in result.ParameterNamedTypeSymbolCollector.ParameterNames)
        {
            var parameterSymbol = result.ParameterNamedTypeSymbolCollector[parameterName];
            var attributes = result.ParameterAttributeCollector[parameterName];
            if (AttributeAccessors.HasAttribute<IgnoreAttribute>(attributes))
            {
                WarnKeyOnIgnoredParameter(parameterName, attributes, logger);
                continue;
            }

            var parentRecordSymbol = result.RecordNamedTypeSymbolCollector[parameterName.RecordName];

            var parameterSchema = TypedParameterSchemaFactory.Create(
                parameterName,
                parameterSymbol,
                attributes,
                parentRecordSymbol,
                context);

            var recordName = parameterName.RecordName;
            if (recordParameterSchemaDictionary.TryGetValue(recordName, out var recordParameters))
            {
                recordParameters.Add(parameterSchema);
            }
            else
            {
                recordParameterSchemaDictionary.Add(recordName, [parameterSchema]);
            }
        }
    }

    public IReadOnlyList<AttributeInfo> GetRecordAttributes(RecordName recordName)
    {
        return recordAttributeDictionary[recordName];
    }

    public IReadOnlyList<ParameterSchemaBase> GetRecordParameterSchemata(RecordName recordName)
    {
        if (recordParameterSchemaDictionary.TryGetValue(recordName, out var recordParameters))
        {
            return recordParameters;
        }

        return [];
    }

    public INamedTypeSymbol GetNamedTypeSymbol(RecordName recordName)
    {
        return recordNamedTypeSymbolDictionary[recordName];
    }

    // [StaticDataRecord] 가 없는 레코드의 [Key] 는 Dictionary 의 값일 때만 쓰이고, 그때는 MapTypeChecker 가 오류로 알린다.
    private void WarnKeyOnIgnoredParameter(
        ParameterName parameterName,
        IReadOnlyList<AttributeInfo> attributes,
        ILogger logger)
    {
        if (!AttributeAccessors.HasAttribute<KeyAttribute>(attributes))
        {
            return;
        }

        var recordAttributes = recordAttributeDictionary[parameterName.RecordName];
        if (!AttributeAccessors.HasAttribute<StaticDataRecordAttribute>(recordAttributes))
        {
            return;
        }

        if (AttributeAccessors.HasAttribute<IgnoreAttribute>(recordAttributes))
        {
            return;
        }

        var message = string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.KeyOnIgnoredParameter,
            parameterName.Name,
            parameterName.RecordName.FullName);
        logger.LogWarning(message);
    }

    private static ParseResult Parse(RecordSchemaLoader.Result loadResult)
    {
        var recordNamedTypeSymbolCollector = new Dictionary<RecordName, INamedTypeSymbol>();
        var recordAttributeCollector = new RecordAttributeCollector();
        var parameterAttributeCollector = new ParameterAttributeCollector();
        var parameterNamedTypeSymbolCollector = new ParameterNamedTypeSymbolCollector(loadResult.SemanticModel);

        foreach (var recordDeclaration in loadResult.RecordDeclarationList)
        {
            if (loadResult.SemanticModel.GetDeclaredSymbol(recordDeclaration) is not INamedTypeSymbol namedTypeSymbol)
            {
                throw new NotSupportedException(string.Format(
                    CultureInfo.CurrentCulture,
                    Messages.Composite.RecordNotNamedTypeSymbol,
                    recordDeclaration.Identifier.ValueText));
            }

            var recordName = new RecordName(namedTypeSymbol);
            recordNamedTypeSymbolCollector.Add(recordName, namedTypeSymbol);

            recordAttributeCollector.Collect(recordName, recordDeclaration, loadResult.SemanticModel);

            if (recordDeclaration.ParameterList is null)
            {
                continue;
            }

            foreach (var parameter in recordDeclaration.ParameterList.Parameters)
            {
                if (string.IsNullOrEmpty(parameter.Identifier.ValueText))
                {
                    continue;
                }

                parameterAttributeCollector.Collect(recordName, parameter, loadResult.SemanticModel);
                parameterNamedTypeSymbolCollector.Collect(recordName, parameter);
            }
        }

        return new(
            recordNamedTypeSymbolCollector,
            recordAttributeCollector,
            parameterAttributeCollector,
            parameterNamedTypeSymbolCollector);
    }

    private sealed class ParseResult
    {
        public Dictionary<RecordName, INamedTypeSymbol> RecordNamedTypeSymbolCollector { get; }
        public RecordAttributeCollector RecordAttributeCollector { get; }
        public ParameterAttributeCollector ParameterAttributeCollector { get; }
        public ParameterNamedTypeSymbolCollector ParameterNamedTypeSymbolCollector { get; }

        public ParseResult(
            Dictionary<RecordName, INamedTypeSymbol> recordNamedTypeSymbolCollector,
            RecordAttributeCollector recordAttributeCollector,
            ParameterAttributeCollector parameterAttributeCollector,
            ParameterNamedTypeSymbolCollector parameterNamedTypeSymbolCollector)
        {
            if (parameterNamedTypeSymbolCollector.Count != parameterAttributeCollector.Count)
            {
                throw new ArgumentException(Messages.ParseResultCountMismatch);
            }

            foreach (var parameterFullName in parameterNamedTypeSymbolCollector.ParameterNames)
            {
                if (!parameterAttributeCollector.ContainsRecord(parameterFullName))
                {
                    throw new ArgumentException(string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.ParseResultParameterNotFound,
                        parameterFullName));
                }
            }

            RecordNamedTypeSymbolCollector = recordNamedTypeSymbolCollector;
            RecordAttributeCollector = recordAttributeCollector;
            ParameterAttributeCollector = parameterAttributeCollector;
            ParameterNamedTypeSymbolCollector = parameterNamedTypeSymbolCollector;
        }
    }
}

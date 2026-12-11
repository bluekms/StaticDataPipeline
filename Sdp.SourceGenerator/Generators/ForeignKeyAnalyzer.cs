using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Sdp.SourceGenerator.Generators;

internal static class ForeignKeyAnalyzer
{
    public static ImmutableArray<RecordFkInfo> CollectRecordFkInfos(
        ImmutableArray<TableInfo> tables,
        Dictionary<string, INamedTypeSymbol?> recordsByTableSetParameter,
        Dictionary<INamedTypeSymbol, ImmutableArray<ParameterAnalysis>> recordParameters,
        CancellationToken cancellationToken)
    {
        var builder = ImmutableArray.CreateBuilder<RecordFkInfo>();
        var cache = new Dictionary<INamedTypeSymbol, FkScope>(SymbolEqualityComparer.Default);

        foreach (var table in tables)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (table.RecordSymbol is null)
            {
                continue;
            }

            var isCached = cache.TryGetValue(table.RecordSymbol, out var scope);
            if (!isCached)
            {
                scope = AnalyzeRootScope(table.RecordSymbol, recordsByTableSetParameter, recordParameters, cancellationToken);
                cache[table.RecordSymbol] = scope;
            }

            if (scope.IsEmpty)
            {
                continue;
            }

            builder.Add(new RecordFkInfo(table.ParameterName, table.RecordSymbol, scope));
        }

        return builder.ToImmutable();
    }

    // 검증기와 분석기가 같은 레코드를 두 번 분석하지 않도록 StaticDataManager 분석 한 번 동안 결과를 나눠 쓴다.
    public static ImmutableArray<ParameterAnalysis> CollectRecordParameters(
        INamedTypeSymbol recordType,
        IMethodSymbol primaryCtor,
        Dictionary<INamedTypeSymbol, ImmutableArray<ParameterAnalysis>> recordParameters,
        CancellationToken cancellationToken)
    {
        var isCached = recordParameters.TryGetValue(recordType, out var parameters);
        if (!isCached)
        {
            parameters = ParameterAnalyzer.CollectParameters(primaryCtor, cancellationToken);
            recordParameters[recordType] = parameters;
        }

        return parameters;
    }

    private static FkScope AnalyzeRootScope(
        INamedTypeSymbol recordType,
        Dictionary<string, INamedTypeSymbol?> recordsByTableSetParameter,
        Dictionary<INamedTypeSymbol, ImmutableArray<ParameterAnalysis>> recordParameters,
        CancellationToken cancellationToken)
    {
        var primaryCtor = SymbolResolver.FindPrimaryConstructor(recordType);
        if (primaryCtor is null)
        {
            return new FkScope(ImmutableArray<FkParameter>.Empty, ImmutableArray<FkChildScope>.Empty);
        }

        var parameters = CollectRecordParameters(recordType, primaryCtor, recordParameters, cancellationToken);
        var nextParameterIndex = 0;

        return AnalyzeScope(recordType, primaryCtor, parameters, recordsByTableSetParameter, ref nextParameterIndex);
    }

    // parameters 는 ParameterAnalyzer 가 primaryCtor.Parameters 와 같은 순서로 돌려준 것이다.
    private static FkScope AnalyzeScope(
        INamedTypeSymbol recordType,
        IMethodSymbol primaryCtor,
        ImmutableArray<ParameterAnalysis> parameters,
        Dictionary<string, INamedTypeSymbol?> recordsByTableSetParameter,
        ref int nextParameterIndex)
    {
        var parameterBuilder = ImmutableArray.CreateBuilder<FkParameter>();
        var childBuilder = ImmutableArray.CreateBuilder<FkChildScope>();

        for (var parameterIndex = 0; parameterIndex < parameters.Length; parameterIndex++)
        {
            var param = primaryCtor.Parameters[parameterIndex];
            var fkParameter = AnalyzeFkParameter(recordType, param, recordsByTableSetParameter, nextParameterIndex);
            if (fkParameter is not null)
            {
                parameterBuilder.Add(fkParameter);
                nextParameterIndex++;
            }

            var childScope = AnalyzeChildScope(param, parameters[parameterIndex], recordsByTableSetParameter, ref nextParameterIndex);
            if (childScope is not null)
            {
                childBuilder.Add(childScope);
            }
        }

        return new FkScope(parameterBuilder.ToImmutable(), childBuilder.ToImmutable());
    }

    private static FkChildScope? AnalyzeChildScope(
        IParameterSymbol param,
        ParameterAnalysis parameter,
        Dictionary<string, INamedTypeSymbol?> recordsByTableSetParameter,
        ref int nextParameterIndex)
    {
        var position = FkNestedPosition.Find(parameter);
        if (position is null)
        {
            return null;
        }

        // nullable 중첩 레코드는 강타입 래퍼만 매퍼가 만들고 나머지는 프로젝트 빌드가 멈추므로 검사 코드를 만들지 않는다.
        // 강타입 래퍼는 안쪽 외래 키가 SDP0229 로 거부되고, 강타입 래퍼 파라미터 자체의 외래 키는 AnalyzeFkParameter 가 다룬다.
        if (position.IsNullable || position.Nested.IsTypeBrandingRecord)
        {
            return null;
        }

        var nestedType = position.Nested.Symbol;
        var nestedCtor = SymbolResolver.FindPrimaryConstructor(nestedType);
        if (nestedCtor is null)
        {
            return null;
        }

        var scope = AnalyzeScope(nestedType, nestedCtor, position.Nested.Parameters, recordsByTableSetParameter, ref nextParameterIndex);
        if (scope.IsEmpty)
        {
            return null;
        }

        return new FkChildScope(param.Name, position.Kind, nestedType, scope);
    }

    private static FkParameter? AnalyzeFkParameter(
        INamedTypeSymbol recordType,
        IParameterSymbol param,
        Dictionary<string, INamedTypeSymbol?> recordsByTableSetParameter,
        int parameterIndex)
    {
        // [ForeignKey] 는 파라미터에 하나만 붙는다. 둘 이상이면 컴파일러가 CS0579 로 프로젝트 빌드를 멈춘다.
        FkBranch? foreignKey = null;
        var switchBranchBuilder = ImmutableArray.CreateBuilder<FkBranch>();
        string? formatsConditionColumn = null;
        string? dateTimeFormat = null;
        string? timeSpanFormat = null;
        foreach (var attr in param.GetAttributes())
        {
            if (!SdpAttributeNames.IsSdpAttribute(attr))
            {
                continue;
            }

            var args = attr.ConstructorArguments;

            if (attr.AttributeClass!.Name == SdpAttributeNames.ForeignKey &&
                args.Length >= 2 &&
                args[0].Value is string tableSetName &&
                args[1].Value is string columnName)
            {
                var resolution = FkTargetResolver.ResolveFkTarget(param.Type, recordsByTableSetParameter, tableSetName, columnName, allowsNullableTarget: false);
                if (resolution is null)
                {
                    continue;
                }

                foreignKey ??= FkBranch.ForeignKey(tableSetName, columnName, resolution);
            }
            else if (attr.AttributeClass.Name == SdpAttributeNames.SwitchForeignKey &&
                     args.Length >= 4 &&
                     args[0].Value is string conditionColumn &&
                     args[1].Value is string conditionValue &&
                     args[2].Value is string switchTableSetName &&
                     args[3].Value is string switchColumnName)
            {
                var conditionParameter = SwitchForeignKeyConditionLiteralBuilder.FindConditionParameter(recordType, conditionColumn);
                if (conditionParameter is null)
                {
                    continue;
                }

                var switchResolution = FkTargetResolver.ResolveFkTarget(param.Type, recordsByTableSetParameter, switchTableSetName, switchColumnName, allowsNullableTarget: true);
                if (switchResolution is null)
                {
                    continue;
                }

                // 조건 타입·값이 유효하지 않은 분기는 진단(SDP0227/0228 등)이 프로젝트 빌드를 막으므로 생성 대상에서 뺀다.
                var conditionType = TypeClassifier.UnwrapNullable(conditionParameter.Type);
                if (!SwitchForeignKeyConditionLiteralBuilder.IsScalarConditionType(conditionType))
                {
                    continue;
                }

                if (!string.Equals(formatsConditionColumn, conditionColumn, StringComparison.Ordinal))
                {
                    SwitchForeignKeyConditionLiteralBuilder.ReadFormats(recordType, conditionColumn, out dateTimeFormat, out timeSpanFormat);
                    formatsConditionColumn = conditionColumn;
                }

                var conditionLiteral = SwitchForeignKeyConditionLiteralBuilder.TryBuild(conditionType, conditionColumn, conditionValue, dateTimeFormat, timeSpanFormat);
                if (conditionLiteral is null)
                {
                    continue;
                }

                switchBranchBuilder.Add(FkBranch.SwitchForeignKey(
                    switchTableSetName,
                    switchColumnName,
                    conditionColumn,
                    conditionValue,
                    conditionLiteral.Code,
                    conditionLiteral.ParsesAtRuntime,
                    dateTimeFormat ?? timeSpanFormat,
                    ResolveConditionDisplayKind(conditionParameter.Type),
                    switchResolution));
            }
        }

        if (foreignKey is null && switchBranchBuilder.Count == 0)
        {
            return null;
        }

        var valueShape = FkTargetResolver.ResolveValueShape(param.Type);

        return new FkParameter(
            parameterIndex,
            param.Name,
            valueShape.ValueType,
            valueShape.Collection,
            valueShape.ValueDisplayMember,
            foreignKey,
            switchBranchBuilder.ToImmutable());
    }

    private static FkConditionDisplayKind ResolveConditionDisplayKind(ITypeSymbol conditionColumnType)
    {
        var conditionType = TypeClassifier.UnwrapNullable(conditionColumnType);
        if (conditionType.SpecialType != SpecialType.System_Boolean)
        {
            return FkConditionDisplayKind.Default;
        }

        return TypeClassifier.IsNullable(conditionColumnType)
            ? FkConditionDisplayKind.NullableBoolean
            : FkConditionDisplayKind.Boolean;
    }
}

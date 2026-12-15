using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Sdp.Csv;
using Sdp.Resources;

namespace Sdp.View;

public static class ViewSetBuildHelper
{
    public static TView Build<TView, TTableSet>(
        TTableSet tableSet,
        string parameterName,
        CsvSource[] readSources,
        Func<TTableSet, TView> buildView,
        ILogger logger)
    {
        var stopwatch = Stopwatch.StartNew();

        TView view;
        try
        {
            view = buildView(tableSet);
        }
        catch (Exception cause)
        {
            throw ViewFailedToBuildError(parameterName, typeof(TView).Name, readSources, cause);
        }

        stopwatch.Stop();

        logger.LogTrace(Messages.BuiltView, parameterName, stopwatch.ElapsedMilliseconds);

        return view;
    }

    // 뷰의 생성자와 Validate 가 던진 예외에는 어느 뷰인지가 없다.
    private static InvalidOperationException ViewFailedToBuildError(
        string parameterName,
        string viewTypeName,
        CsvSource[] readSources,
        Exception cause)
    {
        if (readSources.Length == 0)
        {
            return new InvalidOperationException(
                string.Format(
                    CultureInfo.CurrentCulture,
                    Messages.Composite.ViewFailedToBuild,
                    parameterName,
                    viewTypeName,
                    cause.Message),
                cause);
        }

        var sheets = readSources
            .Select(DescribeReadSource)
            .ToList();

        return new InvalidOperationException(
            string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.ViewFailedToBuildWithSources,
                parameterName,
                viewTypeName,
                string.Join(", ", sheets),
                cause.Message),
            cause);
    }

    private static string DescribeReadSource(CsvSource source)
    {
        return string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.ViewReadSource,
            source.ExcelFileName,
            source.SheetName);
    }

    public static Exception ViewConstructorNotFoundError(string viewTypeName, string tableSetTypeName)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.ViewConstructorNotFound,
            viewTypeName,
            tableSetTypeName));
    }

    public static Exception NullableViewParameterError(string parameterName, string typeName)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.ViewSetParameterMustBeNonNullable,
            parameterName,
            typeName));
    }

    public static Exception ViewTargetsDifferentTableSetError(
        string viewTypeName,
        string viewTableSetName,
        string managerTableSetName)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.ViewTargetsDifferentTableSet,
            viewTypeName,
            viewTableSetName,
            managerTableSetName));
    }

    public static Exception ViewNotPartialError(string viewTypeName)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.ViewMustBePartial,
            viewTypeName));
    }

    public static Exception ViewContainingTypeNotPartialError(string viewTypeName)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.ViewContainingTypeMustBePartial,
            viewTypeName));
    }

    public static Exception CannotEmitError(string typeName)
    {
        return new NotSupportedException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.CannotEmitDueToDiagnostics,
            typeName));
    }

    public static string ViewsFailedToBuildMessage
        => Messages.ViewsFailedToBuild;
}

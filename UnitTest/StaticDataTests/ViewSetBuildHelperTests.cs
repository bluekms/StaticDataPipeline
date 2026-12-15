using System.Globalization;
using Microsoft.Extensions.Logging;
using Sdp.Csv;
using Sdp.View;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.StaticDataTests;

public class ViewSetBuildHelperTests(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("en", "View 'BadCtorView' must have a constructor accepting type 'TableSet'.")]
    [InlineData("ko", "'BadCtorView' 뷰에는 'TableSet' 타입을 받는 생성자가 필요합니다.")]
    public void ViewConstructorNotFoundError_IsLocalized(string locale, string expected)
    {
        var logger = CreateLogger();

        var savedCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
        try
        {
            var ex = ViewSetBuildHelper.ViewConstructorNotFoundError("BadCtorView", "TableSet");
            Assert.Equal(expected, ex.Message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = savedCulture;
        }

        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("en", "Type 'NullableMemberView' of parameter 'Member' cannot be nullable; ViewSet parameters are always populated.")]
    [InlineData("ko", "'Member' 파라미터의 'NullableMemberView' 타입은 nullable 일 수 없습니다. ViewSet 파라미터는 항상 빌더가 채웁니다.")]
    public void NullableViewParameterError_IsLocalized(string locale, string expected)
    {
        var logger = CreateLogger();

        var savedCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
        try
        {
            var ex = ViewSetBuildHelper.NullableViewParameterError("Member", "NullableMemberView");
            Assert.Equal(expected, ex.Message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = savedCulture;
        }

        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("en", "View 'ItemsByCategory' (FailingView): no weapon")]
    [InlineData("ko", "'ItemsByCategory' 뷰(FailingView): no weapon")]
    public void Build_WhenViewThrows_NamesTheView(string locale, string expected)
    {
        var logger = CreateLogger();

        var ex = BuildFailingView(locale, [], logger);

        Assert.Equal(expected, ex.Message);
        Assert.Equal("no weapon", ex.InnerException?.Message);
        Assert.Empty(logger.Logs);
    }

    private static InvalidOperationException BuildFailingView(string locale, CsvSource[] readSources, ILogger logger)
    {
        var savedCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
        try
        {
            return Assert.Throws<InvalidOperationException>(() => ViewSetBuildHelper.Build<FailingView, string>(
                "tables",
                "ItemsByCategory",
                readSources,
                _ => throw new FormatException("no weapon"),
                logger));
        }
        finally
        {
            CultureInfo.CurrentUICulture = savedCulture;
        }
    }

    private sealed class FailingView;

    private TestOutputLogger<ViewSetBuildHelperTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ViewSetBuildHelperTests>() is not TestOutputLogger<ViewSetBuildHelperTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}

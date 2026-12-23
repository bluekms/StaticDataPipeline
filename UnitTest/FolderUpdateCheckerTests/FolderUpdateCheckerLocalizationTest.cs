using System.Globalization;
using ExcelColumnExtractor.Checkers;
using ExcelColumnExtractor.Scanners;
using Microsoft.Extensions.Logging;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.FolderUpdateCheckerTests;

public partial class FolderUpdateCheckerLocalizationTest(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("en", "File added during extraction: Foo")]
    [InlineData("ko", "추출하는 동안 파일이 추가되었습니다: Foo")]
    [InlineData("ja", "抽出中にファイルが追加されました: Foo")]
    [InlineData("zh-Hans", "提取过程中添加了文件：Foo")]
    [InlineData("zh-Hant", "擷取期間新增了檔案：Foo")]
    [InlineData("zh-CN", "提取过程中添加了文件：Foo")]
    [InlineData("zh-TW", "擷取期間新增了檔案：Foo")]
    public void AddedMessage_ByLocale(string locale, string expected)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Trace);
        if (factory.CreateLogger<FolderUpdateCheckerLocalizationTest>() is not TestOutputLogger<FolderUpdateCheckerLocalizationTest> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        var savedCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
        try
        {
            var now = DateTime.UtcNow;
            var dummy = new Dictionary<string, DateTime> { { "dummy", now } };
            var added = new Dictionary<string, DateTime>
            {
                { "dummy", now },
                { "Foo", now }
            };

            var before = new FolderState("DummyPath", dummy);
            var after = new FolderState("DummyPath", added);

            FolderUpdateChecker.Check(before, after, logger);

            Assert.Single(logger.Logs);
            Assert.Equal(expected, logger.Logs.First().Message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = savedCulture;
        }
    }

    [Theory]
    [InlineData("en", "File removed during extraction: Foo")]
    [InlineData("ko", "추출하는 동안 파일이 삭제되었습니다: Foo")]
    [InlineData("ja", "抽出中にファイルが削除されました: Foo")]
    [InlineData("zh-Hans", "提取过程中删除了文件：Foo")]
    [InlineData("zh-Hant", "擷取期間刪除了檔案：Foo")]
    public void RemovedMessage_ByLocale(string locale, string expected)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Trace);
        if (factory.CreateLogger<FolderUpdateCheckerLocalizationTest>() is not TestOutputLogger<FolderUpdateCheckerLocalizationTest> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        var savedCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
        try
        {
            var now = DateTime.UtcNow;
            var dummy = new Dictionary<string, DateTime>
            {
                { "dummy", now },
                { "Foo", now }
            };
            var removed = new Dictionary<string, DateTime> { { "dummy", now } };

            var before = new FolderState("DummyPath", dummy);
            var after = new FolderState("DummyPath", removed);

            FolderUpdateChecker.Check(before, after, logger);

            Assert.Single(logger.Logs);
            Assert.Equal(expected, logger.Logs.First().Message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = savedCulture;
        }
    }

    [Theory]
    [InlineData("en", "File changed during extraction: dummy")]
    [InlineData("ko", "추출하는 동안 파일이 수정되었습니다: dummy")]
    [InlineData("ja", "抽出中にファイルが変更されました: dummy")]
    [InlineData("zh-Hans", "提取过程中修改了文件：dummy")]
    [InlineData("zh-Hant", "擷取期間修改了檔案：dummy")]
    public void UpdatedMessage_ByLocale(string locale, string expected)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Trace);
        if (factory.CreateLogger<FolderUpdateCheckerLocalizationTest>() is not TestOutputLogger<FolderUpdateCheckerLocalizationTest> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        var savedCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
        try
        {
            var now = DateTime.UtcNow;
            var beforeState = new Dictionary<string, DateTime> { { "dummy", now.AddSeconds(-1) } };
            var afterState = new Dictionary<string, DateTime> { { "dummy", now } };

            var before = new FolderState("DummyPath", beforeState);
            var after = new FolderState("DummyPath", afterState);

            FolderUpdateChecker.Check(before, after, logger);

            Assert.Single(logger.Logs);
            Assert.Equal(expected, logger.Logs.First().Message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = savedCulture;
        }
    }
}

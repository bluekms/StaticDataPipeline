using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace UnitTest.Utility;

// 테이블은 병렬로 로드되어 Trace 로그가 여러 스레드에서 동시에 온다.
public sealed class ConcurrentTestLogger<T> : ILogger<T>
{
    public ConcurrentQueue<LoggedMessage> Logs { get; } = new();

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);

        Logs.Enqueue(new LoggedMessage(logLevel, formatter(state, exception)));
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return true;
    }

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
    {
        return null;
    }

    public sealed record LoggedMessage(LogLevel LogLevel, string Message);
}

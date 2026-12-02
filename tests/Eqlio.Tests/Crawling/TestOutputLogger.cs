using Microsoft.Extensions.Logging;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>Writes log messages to a test's output, so a failing crawl test shows what the scanner did.</summary>
public sealed class TestOutputLogger<T>(ITestOutputHelper output) : ILogger<T>
{
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        try
        {
            output.WriteLine($"[{logLevel}] {formatter(state, exception)}{(exception is null ? string.Empty : Environment.NewLine + exception)}");
        }
        catch (InvalidOperationException)
        {
            // The test has finished.
        }
    }
}

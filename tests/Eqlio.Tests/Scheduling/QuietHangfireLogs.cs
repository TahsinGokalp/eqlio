using Hangfire.Logging;

namespace Eqlio.Tests.Scheduling;

/// <summary>
/// The job library logs through a provider shared by the whole process, which an API test sets to its own logger
/// factory and leaves disposed when it ends. Tests that build the library's objects themselves reset it first.
/// </summary>
internal sealed class QuietHangfireLogs : ILogProvider, ILog
{
    public static void Use() => LogProvider.SetCurrentLogProvider(new QuietHangfireLogs());

    public ILog GetLogger(string name) => this;

    public bool Log(LogLevel logLevel, Func<string>? messageFunc, Exception? exception = null) => false;
}

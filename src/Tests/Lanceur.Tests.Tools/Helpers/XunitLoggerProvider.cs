using Microsoft.Extensions.Logging;
using Xunit;

namespace Lanceur.Tests.Tools.Helpers;

public sealed class XunitLoggerProvider(ITestOutputHelper output) : ILoggerProvider
{
    #region Methods

    public ILogger CreateLogger(string categoryName) => new XunitLogger(output, categoryName);

    public void Dispose() { }

    #endregion

    private sealed class XunitLogger(ITestOutputHelper output, string category) : ILogger
    {
        #region Methods

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter)
        {
            output.WriteLine($"[{logLevel}] {category}: {formatter(state, exception)}");
            if (exception is not null)
            {
                output.WriteLine(exception.ToString());
            }
        }

        #endregion
    }
}
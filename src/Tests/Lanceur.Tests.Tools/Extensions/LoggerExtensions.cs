using Microsoft.Extensions.Logging;
using NSubstitute;

namespace Lanceur.Tests.Tools.Extensions;

public static class LoggerExtensions
{
    #region Methods

    /// <summary>
    ///     Indicates whether the substituted logger received a log entry at the specified level.
    /// </summary>
    /// <remarks>
    ///     <c>ILogger.Log&lt;TState&gt;</c> is called with an internal state type, so
    ///     <c>Received().Log(...)</c> cannot match it: the received calls are inspected instead.
    /// </remarks>
    public static bool ReceivedLog(this ILogger logger, LogLevel level)
        => logger.ReceivedCalls()
                 .Any(call => call.GetMethodInfo().Name == nameof(ILogger.Log)
                              && call.GetArguments()[0] is LogLevel l
                              && l == level
                 );

    #endregion
}
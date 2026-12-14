using System.Diagnostics;

namespace KeyGate.API.ErrorHandling;

/// <summary>
/// The exception middleware logs nothing once a handler answers, so each handler records what it could not expect.
/// </summary>
internal static partial class FailureLog
{
    public static void RecordUnexpectedFailure(this ILogger logger, HttpContext httpContext, Exception exception) =>
        // The same identifier the ProblemDetails answer carries.
        logger.WriteFailure(exception, Activity.Current?.Id ?? httpContext.TraceIdentifier);

    [LoggerMessage(LogLevel.Error, "Unexpected failure, trace id {TraceId}")]
    private static partial void WriteFailure(this ILogger logger, Exception exception, string traceId);
}

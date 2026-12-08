using System.Diagnostics;

namespace TodoApp.Server.Host.Observability;

/// <summary>
/// Returns the request's correlation ID (its W3C TraceId) in the <c>X-Correlation-ID</c> response header,
/// so a user or the desktop client can quote it and we can find the matching log lines.
/// </summary>
internal sealed class CorrelationIdHeaderMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-ID";

    public Task InvokeAsync(HttpContext context)
    {
        // ASP.NET Core starts an Activity per request; its TraceId is continued from an incoming `traceparent` header if present.
        Activity? requestActivity = Activity.Current;
        if (requestActivity is not null)
        {
            context.Response.Headers[HeaderName] = requestActivity.TraceId.ToString();
        }

        return next(context);
    }
}

using Microsoft.AspNetCore.HttpLogging;

namespace TodoApp.Server.Host.Observability;

/// <summary>Logging and request tracing for the server (NFR-13, ADR-0018). Content-free by construction (NFR-07).</summary>
internal static class ObservabilityExtensions
{
    public static WebApplicationBuilder AddObservability(this WebApplicationBuilder builder)
    {
        // One JSON object per line on stdout; the container platform collects it.
        builder.Logging.ClearProviders();
        builder.Logging.AddJsonConsole(options =>
        {
            options.IncludeScopes = true;
            options.UseUtcTimestamp = true;
            options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
        });

        // Puts the request's W3C TraceId (our correlation ID) on every log line written while handling it.
        builder.Logging.Configure(options =>
            options.ActivityTrackingOptions = ActivityTrackingOptions.TraceId | ActivityTrackingOptions.SpanId);

        // One line per request with an allow-list of fields. Never query strings, headers or bodies: they can carry content.
        builder.Services.AddHttpLogging(options =>
        {
            options.LoggingFields = HttpLoggingFields.RequestMethod
                | HttpLoggingFields.RequestPath
                | HttpLoggingFields.ResponseStatusCode
                | HttpLoggingFields.Duration;
            options.CombineLogs = true;
        });

        return builder;
    }

    public static WebApplication UseObservability(this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdHeaderMiddleware>();
        app.UseHttpLogging();
        return app;
    }
}

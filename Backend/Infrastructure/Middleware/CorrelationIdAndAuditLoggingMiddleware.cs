using System.Diagnostics;
using Backend.Core.Extensions;
using Backend.Core.Services;

namespace Backend.Infrastructure.Middleware;

/// <summary>
/// ISO/IEC 27001 A.8.15 request correlation, structured telemetry logging, and automated
/// security-denial (401/403) audit recording with strict log-injection protection.
/// </summary>
public class CorrelationIdAndAuditLoggingMiddleware
{
    public const string CorrelationIdHeader = "X-Correlation-ID";

    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdAndAuditLoggingMiddleware> _logger;

    public CorrelationIdAndAuditLoggingMiddleware(
        RequestDelegate next,
        ILogger<CorrelationIdAndAuditLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IAuditService auditService)
    {
        var incoming = context.Request.Headers[CorrelationIdHeader].FirstOrDefault();
        var correlationId = AuditService.SanitizeCorrelationId(incoming) ?? Guid.NewGuid().ToString("N");

        context.TraceIdentifier = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationIdHeader] = correlationId;
            return Task.CompletedTask;
        });

        var stopwatch = Stopwatch.StartNew();

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId
        }))
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(
                    ex,
                    "ISO27001_HTTP_ERROR Method={Method} Path={Path} ElapsedMs={ElapsedMs} CorrelationId={CorrelationId}",
                    context.Request.Method,
                    context.Request.Path.Value ?? "/",
                    stopwatch.ElapsedMilliseconds,
                    correlationId);
                throw;
            }

            stopwatch.Stop();

            Guid? actorUserId = context.User.TryGetUserId(out var parsedId) ? parsedId : null;
            var statusCode = context.Response.StatusCode;

            _logger.LogInformation(
                "ISO27001_HTTP_ACCESS Method={Method} Path={Path} StatusCode={StatusCode} ElapsedMs={ElapsedMs} ActorUserId={ActorUserId} CorrelationId={CorrelationId}",
                context.Request.Method,
                context.Request.Path.Value ?? "/",
                statusCode,
                stopwatch.ElapsedMilliseconds,
                actorUserId?.ToString() ?? "anonymous",
                correlationId);

            if (context.Request.Path.StartsWithSegments("/api") &&
                (statusCode == StatusCodes.Status401Unauthorized || statusCode == StatusCodes.Status403Forbidden))
            {
                var action = statusCode == StatusCodes.Status401Unauthorized
                    ? "Security.Unauthorized"
                    : "Security.Forbidden";

                await auditService.RecordAsync(
                    action: action,
                    entityType: "HttpEndpoint",
                    entityId: $"{context.Request.Method} {context.Request.Path.Value}",
                    actorUserId: actorUserId,
                    outcome: "Denied",
                    details: $"HTTP {statusCode} access denial",
                    correlationId: correlationId);
            }
        }
    }
}

namespace Backend.Infrastructure.Middleware;

/// <summary>
/// Enforces ISO/IEC 27001 & OWASP baseline HTTP security headers on every API response.
/// </summary>
public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
            headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";

            if (context.Request.Path.StartsWithSegments("/api") &&
                context.User?.Identity?.IsAuthenticated == true)
            {
                headers["Cache-Control"] = "no-store";
            }

            return Task.CompletedTask;
        });

        await _next(context);
    }
}

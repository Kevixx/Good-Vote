using System.Security.Claims;
using Backend.Core.Services;
using Backend.Infrastructure.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;
using Moq;

namespace Backend.Tests.Middleware;

public class IsoSecurityMiddlewareTests
{
    [Fact]
    public async Task SecurityHeadersMiddleware_AddsBaselineHeaders_AndNoStoreForAuthenticatedApi()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/candidate";
        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())], "TestAuth"));

        var startingCallbacks = new List<Func<Task>>();
        var responseFeature = new Mock<IHttpResponseFeature>();
        var headers = new HeaderDictionary();
        responseFeature.SetupGet(f => f.Headers).Returns(headers);
        responseFeature.SetupProperty(f => f.StatusCode, 200);
        responseFeature.Setup(f => f.OnStarting(It.IsAny<Func<object, Task>>(), It.IsAny<object>()))
            .Callback<Func<object, Task>, object>((cb, state) => startingCallbacks.Add(() => cb(state)));
        context.Features.Set(responseFeature.Object);

        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask);

        // Act
        await middleware.InvokeAsync(context);
        foreach (var cb in startingCallbacks) await cb();

        // Assert
        Assert.Equal("nosniff", headers["X-Content-Type-Options"]);
        Assert.Equal("DENY", headers["X-Frame-Options"]);
        Assert.Equal("strict-origin-when-cross-origin", headers["Referrer-Policy"]);
        Assert.Contains("default-src 'none'", headers["Content-Security-Policy"].ToString());
        Assert.Equal("no-store", headers["Cache-Control"]);
    }

    [Fact]
    public async Task CorrelationMiddleware_SanitizesIncomingHeader_AndAudits401Denials()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<CorrelationIdAndAuditLoggingMiddleware>>();
        var auditMock = new Mock<IAuditService>();
        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/news";
        context.Request.Headers[CorrelationIdAndAuditLoggingMiddleware.CorrelationIdHeader] = "req-abc\r\nFAKE";

        var middleware = new CorrelationIdAndAuditLoggingMiddleware(
            ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            },
            loggerMock.Object);

        // Act
        await middleware.InvokeAsync(context, auditMock.Object);

        // Assert
        Assert.Equal("req-abcFAKE", context.TraceIdentifier);
        auditMock.Verify(
            a => a.RecordAsync(
                "Security.Unauthorized",
                "HttpEndpoint",
                "POST /api/news",
                null,
                "Denied",
                It.IsAny<string>(),
                "req-abcFAKE"),
            Times.Once);
    }

    [Fact]
    public async Task CorrelationMiddleware_Audits403DenialsWithActorId_AndRethrowsExceptions()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<CorrelationIdAndAuditLoggingMiddleware>>();
        var auditMock = new Mock<IAuditService>();
        var actorId = Guid.NewGuid();
        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/party";
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, actorId.ToString())], "TestAuth"));

        var forbiddenMiddleware = new CorrelationIdAndAuditLoggingMiddleware(
            ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            },
            loggerMock.Object);

        // Act
        await forbiddenMiddleware.InvokeAsync(context, auditMock.Object);

        // Assert
        Assert.False(string.IsNullOrWhiteSpace(context.TraceIdentifier));
        auditMock.Verify(
            a => a.RecordAsync(
                "Security.Forbidden",
                "HttpEndpoint",
                "POST /api/party",
                actorId,
                "Denied",
                It.IsAny<string>(),
                context.TraceIdentifier),
            Times.Once);

        // Exception rethrow branch
        var throwingMiddleware = new CorrelationIdAndAuditLoggingMiddleware(
            _ => throw new InvalidOperationException("Boom"),
            loggerMock.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            throwingMiddleware.InvokeAsync(new DefaultHttpContext(), auditMock.Object));
    }
}

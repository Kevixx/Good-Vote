using Backend.Controllers;
using Backend.Core.DTOs;
using Backend.Core.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;

namespace Backend.Tests.Controllers;

public class IngestionControllerTests
{
    private readonly Mock<IIngestionService> _serviceMock = new();

    private static IngestionController CreateController(
        IIngestionService service,
        string? configuredKey,
        string? requestHeaderKey)
    {
        var configValues = new Dictionary<string, string?>();
        if (configuredKey != null) configValues["Ingestion:ApiKey"] = configuredKey;

        var config = new ConfigurationBuilder().AddInMemoryCollection(configValues).Build();
        var controller = new IngestionController(service, config)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        if (requestHeaderKey != null)
        {
            controller.HttpContext.Request.Headers[IngestionController.IngestionKeyHeader] = requestHeaderKey;
        }

        return controller;
    }

    [Fact]
    public async Task SyncBatch_WhenKeyMissingUnconfiguredOrInvalid_ReturnsUnauthorized()
    {
        var batch = new IngestCivicBatchDto { ChannelName = "Test", Items = [new IngestCivicEventDto()] };

        var unconfigured = CreateController(_serviceMock.Object, configuredKey: null, requestHeaderKey: "any-key");
        Assert.IsType<UnauthorizedObjectResult>(await unconfigured.SyncBatch(batch));

        var missingHeader = CreateController(_serviceMock.Object, configuredKey: "secret-123", requestHeaderKey: null);
        Assert.IsType<UnauthorizedObjectResult>(await missingHeader.SyncBatch(batch));

        var wrongKey = CreateController(_serviceMock.Object, configuredKey: "secret-123", requestHeaderKey: "wrong-key");
        Assert.IsType<UnauthorizedObjectResult>(await wrongKey.SyncBatch(batch));
    }

    [Fact]
    public async Task SyncBatch_WhenKeyValid_ReturnsOkOrBadRequest()
    {
        var batch = new IngestCivicBatchDto { ChannelName = "Folketinget", Items = [new IngestCivicEventDto()] };
        _serviceMock.Setup(s => s.IngestBatchAsync(batch))
            .ReturnsAsync(new IngestionBatchResultDto { ChannelName = "Folketinget", IngestedCount = 3 });

        var controller = CreateController(_serviceMock.Object, "secret-123", "secret-123");
        var ok = Assert.IsType<OkObjectResult>(await controller.SyncBatch(batch));
        var payload = Assert.IsType<IngestionBatchResultDto>(ok.Value);
        Assert.Equal(3, payload.IngestedCount);

        _serviceMock.Setup(s => s.IngestBatchAsync(batch)).ThrowsAsync(new ArgumentException("Empty batch"));
        Assert.IsType<BadRequestObjectResult>(await controller.SyncBatch(batch));
    }
}

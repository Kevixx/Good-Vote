using System.Net;
using System.Text;
using System.Text.Json;
using IngestionWorker.Connectors;
using IngestionWorker.Contracts;
using IngestionWorker.Services;
using Microsoft.Extensions.Logging;
using Moq;

namespace Backend.Tests.Ingestion;

public class IngestionWorkerTests
{
    private sealed class StubHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(responder(request));
    }

    [Fact]
    public async Task FolketingetODataConnector_ParsesOfficialBillsIntoCanonicalTier1Events()
    {
        // Arrange
        const string json = """
        {
          "value": [
            {
              "id": 4201,
              "titel": "Forslag til lov om grøn kollektiv trafik",
              "resume": "Loven afsætter midler til elektriske busser i hele landet.",
              "opdateringsdato": "2026-12-06T08:30:00"
            },
            {
              "id": 4202,
              "titel": "No"
            }
          ]
        }
        """;

        using var client = new HttpClient(new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        }));
        var connector = new FolketingetODataConnector(client);

        // Act
        var items = await connector.FetchLatestAsync();

        // Assert
        var bill = Assert.Single(items);
        Assert.Equal("dk-ft-sag-4201", bill.ExternalSourceId);
        Assert.Equal("Tier1Official", bill.SourceTier);
        Assert.Equal("Danish Parliament", bill.SourceOwnership);
        Assert.Equal("Denmark", bill.Country);
        Assert.Equal("LawOrReform", bill.Type);
        Assert.Equal("Neutral", bill.Outcome);
    }

    [Fact]
    public async Task EuParliamentOpenDataConnector_ParsesSupranationalProcedures()
    {
        // Arrange
        const string json = """
        {
          "data": [
            {
              "id": "https://data.europarl.europa.eu/eli/dl/proc/2026-0142",
              "identifier": "2026-0142",
              "label": "Digital Transparency and Open Elections Directive"
            }
          ]
        }
        """;

        using var client = new HttpClient(new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/ld+json")
        }));
        var connector = new EuParliamentOpenDataConnector(client);

        // Act
        var items = await connector.FetchLatestAsync();

        // Assert
        var proc = Assert.Single(items);
        Assert.Equal("eu-ep-proc-2026-0142", proc.ExternalSourceId);
        Assert.Equal("Supranational", proc.Scope);
        Assert.Equal("Official EU Institution", proc.SourceOwnership);
    }

    [Fact]
    public async Task IngestionRunner_PostsBatchesWithKey_AndIsolatesFailingConnectors()
    {
        // Arrange
        var failingConnector = new Mock<ICivicChannelConnector>();
        failingConnector.SetupGet(c => c.ChannelName).Returns("BrokenChannel");
        failingConnector.Setup(c => c.FetchLatestAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Upstream timeout"));

        var workingConnector = new Mock<ICivicChannelConnector>();
        workingConnector.SetupGet(c => c.ChannelName).Returns("Folketinget");
        workingConnector.Setup(c => c.FetchLatestAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new IngestCivicEvent(
                    "Folketinget Open Data", "Tier1Official", "Danish Parliament",
                    "dk-ft-1", "https://oda.ft.dk/api/Sag(1)", "Clean Energy Act",
                    "Official legislative bill on clean municipal energy.",
                    "LawOrReform", "Neutral", "National", "Denmark", null, null, null, null, DateTime.UtcNow)
            ]);

        string? receivedKey = null;
        using var backendClient = new HttpClient(new StubHttpHandler(req =>
        {
            receivedKey = req.Headers.TryGetValues(IngestionRunner.IngestionKeyHeader, out var vals)
                ? vals.FirstOrDefault()
                : null;
            var payload = JsonSerializer.Serialize(new IngestionBatchResult("Folketinget", 1, 0, 0, []));
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };
        }));

        var logger = new Mock<ILogger<IngestionRunner>>();
        var runner = new IngestionRunner(
            [failingConnector.Object, workingConnector.Object],
            backendClient,
            "http://localhost:5030",
            "nightly-secret-key",
            logger.Object);

        // Act
        var results = await runner.RunOnceAsync();

        // Assert
        var batchResult = Assert.Single(results);
        Assert.Equal("Folketinget", batchResult.ChannelName);
        Assert.Equal(1, batchResult.IngestedCount);
        Assert.Equal("nightly-secret-key", receivedKey);
    }
}

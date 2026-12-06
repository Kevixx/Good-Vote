using System.Net.Http.Json;
using IngestionWorker.Contracts;
using Microsoft.Extensions.Logging;

namespace IngestionWorker.Services;

/// <summary>
/// Orchestrates all registered Tier-1 civic channel connectors with fault isolation
/// and pushes normalized batches into GoodVote Backend's /api/ingestion/sync endpoint.
/// </summary>
public class IngestionRunner
{
    public const string IngestionKeyHeader = "X-Ingestion-Key";

    private readonly IEnumerable<ICivicChannelConnector> _connectors;
    private readonly HttpClient _backendClient;
    private readonly string _syncUrl;
    private readonly string _ingestionApiKey;
    private readonly ILogger<IngestionRunner> _logger;

    public IngestionRunner(
        IEnumerable<ICivicChannelConnector> connectors,
        HttpClient backendClient,
        string apiBaseUrl,
        string ingestionApiKey,
        ILogger<IngestionRunner> logger)
    {
        _connectors = connectors;
        _backendClient = backendClient;
        _syncUrl = $"{apiBaseUrl.TrimEnd('/')}/api/ingestion/sync";
        _ingestionApiKey = ingestionApiKey;
        _logger = logger;
    }

    public async Task<IReadOnlyList<IngestionBatchResult>> RunOnceAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<IngestionBatchResult>();

        foreach (var connector in _connectors)
        {
            try
            {
                _logger.LogInformation("Starting nightly ingestion for channel {Channel}", connector.ChannelName);
                var items = await connector.FetchLatestAsync(cancellationToken);

                if (items.Count == 0)
                {
                    _logger.LogInformation("Channel {Channel} returned 0 records", connector.ChannelName);
                    continue;
                }

                using var request = new HttpRequestMessage(HttpMethod.Post, _syncUrl)
                {
                    Content = JsonContent.Create(new IngestCivicBatch(connector.ChannelName, items.ToList()))
                };
                request.Headers.Add(IngestionKeyHeader, _ingestionApiKey);

                using var response = await _backendClient.SendAsync(request, cancellationToken);
                response.EnsureSuccessStatusCode();

                var batchResult = await response.Content.ReadFromJsonAsync<IngestionBatchResult>(cancellationToken: cancellationToken);
                if (batchResult != null)
                {
                    results.Add(batchResult);
                    _logger.LogInformation(
                        "Synced channel {Channel}: Ingested={Ingested} Duplicates={Duplicates} Rejected={Rejected}",
                        batchResult.ChannelName,
                        batchResult.IngestedCount,
                        batchResult.SkippedDuplicateCount,
                        batchResult.RejectedCount);
                }
            }
            catch (Exception ex)
            {
                // Fault isolation: one external parliament API outage never blocks other channels
                _logger.LogError(ex, "Ingestion failed for channel {Channel}", connector.ChannelName);
            }
        }

        return results;
    }
}

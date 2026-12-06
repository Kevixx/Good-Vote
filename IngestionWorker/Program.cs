using IngestionWorker.Connectors;
using IngestionWorker.Contracts;
using IngestionWorker.Services;
using Microsoft.Extensions.Logging;

using var loggerFactory = LoggerFactory.Create(builder =>
{
    builder.AddJsonConsole(options =>
    {
        options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
        options.UseUtcTimestamp = true;
    });
});

var logger = loggerFactory.CreateLogger<IngestionRunner>();

var apiBaseUrl = Environment.GetEnvironmentVariable("GOODVOTE_API_BASE_URL") ?? "http://localhost:5030";
var ingestionApiKey = Environment.GetEnvironmentVariable("GOODVOTE_INGESTION_API_KEY");

if (string.IsNullOrWhiteSpace(ingestionApiKey))
{
    logger.LogError("GOODVOTE_INGESTION_API_KEY is not configured. Aborting nightly ingestion safely.");
    return 1;
}

using var externalHttp = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
externalHttp.DefaultRequestHeaders.UserAgent.ParseAdd("GoodVote-CivicIngestionWorker/1.0 (+https://goodvote.vercel.app)");

using var backendHttp = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

ICivicChannelConnector[] connectors =
[
    new FolketingetODataConnector(externalHttp),
    new EuParliamentOpenDataConnector(externalHttp)
];

var runner = new IngestionRunner(connectors, backendHttp, apiBaseUrl, ingestionApiKey, logger);
var results = await runner.RunOnceAsync();

logger.LogInformation(
    "Nightly civic ingestion complete across {ChannelCount} synced channels. Total ingested={TotalIngested}, duplicates={TotalDuplicates}",
    results.Count,
    results.Sum(r => r.IngestedCount),
    results.Sum(r => r.SkippedDuplicateCount));

return 0;

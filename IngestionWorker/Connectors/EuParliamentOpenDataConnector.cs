using System.Text.Json;
using IngestionWorker.Contracts;

namespace IngestionWorker.Connectors;

/// <summary>
/// Tier-1 Official Connector for the European Parliament Open Data Portal (https://data.europarl.europa.eu/api/v2/).
/// Extracts supranational legislative procedures for EU-wide transparency.
/// </summary>
public class EuParliamentOpenDataConnector : ICivicChannelConnector
{
    public const string DefaultEndpoint =
        "https://data.europarl.europa.eu/api/v2/procedures?format=application%2Fld%2Bjson&limit=15";

    private readonly HttpClient _httpClient;
    private readonly string _endpoint;

    public string ChannelName => "European Parliament Open Data (EU)";

    public EuParliamentOpenDataConnector(HttpClient httpClient, string endpoint = DefaultEndpoint)
    {
        _httpClient = httpClient;
        _endpoint = endpoint;
    }

    public async Task<IReadOnlyList<IngestCivicEvent>> FetchLatestAsync(CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, _endpoint);
        request.Headers.Accept.ParseAdd("application/ld+json");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        if (!doc.RootElement.TryGetProperty("data", out var items) || items.ValueKind != JsonValueKind.Array)
            return [];

        var results = new List<IngestCivicEvent>();

        foreach (var entry in items.EnumerateArray())
        {
            var identifier = ReadString(entry, "identifier") ?? ReadString(entry, "id");
            if (string.IsNullOrWhiteSpace(identifier)) continue;

            var label = ReadString(entry, "label") ?? ReadString(entry, "process_title") ?? identifier;
            if (label.Length < 5) label = $"EU Procedure {identifier}";

            var summary = $"Official European Parliament legislative procedure ({identifier}): {label}";
            var sourceUrl = ReadString(entry, "id") is { } uri && uri.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? uri
                : $"https://data.europarl.europa.eu/eli/dl/proc/{Uri.EscapeDataString(identifier)}";

            results.Add(new IngestCivicEvent(
                SourceName: "European Parliament Open Data",
                SourceTier: "Tier1Official",
                SourceOwnership: "Official EU Institution",
                ExternalSourceId: $"eu-ep-proc-{identifier}",
                SourceUrl: sourceUrl,
                Title: Truncate(label, 180),
                Summary: Truncate(summary, 500),
                Type: "LawOrReform",
                Outcome: "Neutral",
                Scope: "Supranational",
                Country: null,
                Region: "European Union",
                City: null,
                LawDocumentText: null,
                AiSummary: null,
                PublishedAtUtc: DateTime.UtcNow));
        }

        return results;
    }

    private static string? ReadString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var prop) || prop.ValueKind != JsonValueKind.String)
            return null;
        var val = prop.GetString()?.Trim();
        return string.IsNullOrWhiteSpace(val) ? null : val;
    }

    private static string Truncate(string text, int maxLength) =>
        text.Length <= maxLength ? text : text[..maxLength].TrimEnd();
}

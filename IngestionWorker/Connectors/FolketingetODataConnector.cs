using System.Text.Json;
using IngestionWorker.Contracts;

namespace IngestionWorker.Connectors;

/// <summary>
/// Tier-1 Official Connector for Denmark's Parliament Open Data API (Folketinget ODA: https://oda.ft.dk/api/).
/// Fetches recent legislative bills/proposals (Sag) with canonical IDs for nightly deduplicated sync.
/// </summary>
public class FolketingetODataConnector : ICivicChannelConnector
{
    public const string DefaultEndpoint =
        "https://oda.ft.dk/api/Sag?$orderby=opdateringsdato%20desc&$top=15";

    private readonly HttpClient _httpClient;
    private readonly string _endpoint;

    public string ChannelName => "Folketinget Open Data (DK)";

    public FolketingetODataConnector(HttpClient httpClient, string endpoint = DefaultEndpoint)
    {
        _httpClient = httpClient;
        _endpoint = endpoint;
    }

    public async Task<IReadOnlyList<IngestCivicEvent>> FetchLatestAsync(CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(_endpoint, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        if (!doc.RootElement.TryGetProperty("value", out var items) || items.ValueKind != JsonValueKind.Array)
            return [];

        var results = new List<IngestCivicEvent>();

        foreach (var entry in items.EnumerateArray())
        {
            if (!entry.TryGetProperty("id", out var idProp)) continue;
            var rawId = idProp.ToString();
            var title = ReadString(entry, "titel") ?? ReadString(entry, "titelkort");
            if (string.IsNullOrWhiteSpace(title) || title.Length < 5) continue;

            var resume = ReadString(entry, "resume");
            var summary = !string.IsNullOrWhiteSpace(resume) && resume.Length >= 15
                ? Truncate(resume, 500)
                : Truncate($"Official Folketinget legislative record: {title}", 500);

            DateTime? updatedUtc = null;
            var rawDate = ReadString(entry, "opdateringsdato");
            if (DateTime.TryParse(rawDate, out var parsed))
            {
                updatedUtc = DateTime.SpecifyKind(parsed, DateTimeKind.Utc);
            }

            results.Add(new IngestCivicEvent(
                SourceName: "Folketinget Open Data",
                SourceTier: "Tier1Official",
                SourceOwnership: "Danish Parliament",
                ExternalSourceId: $"dk-ft-sag-{rawId}",
                SourceUrl: $"https://oda.ft.dk/api/Sag({rawId})",
                Title: Truncate(title, 180),
                Summary: summary,
                Type: "LawOrReform",
                Outcome: "Neutral",
                Scope: "National",
                Country: "Denmark",
                Region: null,
                City: null,
                LawDocumentText: resume,
                AiSummary: null,
                PublishedAtUtc: updatedUtc));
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

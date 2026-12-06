using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Backend.Core.DTOs;

namespace Backend.Core.Services;

public class LawSummaryService : ILawSummaryService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public LawSummaryService(IHttpClientFactory httpClientFactory, IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    public async Task<LawSummaryDto> SummarizeAsync(SummarizeLawRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.DocumentText) || request.DocumentText.Trim().Length < 20)
        {
            throw new ArgumentException("Please provide at least 20 characters of law or reform text to summarize.");
        }

        var apiKey = _configuration["Ai:GeminiApiKey"];
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            var aiResult = await TrySummarizeWithGeminiAsync(request, apiKey);
            if (aiResult != null) return aiResult;
        }

        return BuildDeterministicSummary(request);
    }

    private async Task<LawSummaryDto?> TrySummarizeWithGeminiAsync(SummarizeLawRequestDto request, string apiKey)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(15);

            var prompt =
                "You are a strictly neutral, non-partisan civic law summarizer for everyday citizens. " +
                "Summarize the following law or reform in plain, easy-to-read English (max 3 short sentences) " +
                "and list 3 concise neutral bullet points of practical impacts. Avoid partisan opinions.\n\n" +
                $"Title: {request.Title}\nText:\n{request.DocumentText}";

            var endpoint =
                $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={Uri.EscapeDataString(apiKey)}";

            var payload = new
            {
                contents = new[]
                {
                    new { parts = new[] { new { text = prompt } } }
                }
            };

            using var response = await client.PostAsJsonAsync(endpoint, payload);
            if (!response.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var text = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            if (string.IsNullOrWhiteSpace(text)) return null;

            var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var bullets = lines
                .Where(l => l.StartsWith('-') || l.StartsWith('*'))
                .Select(l => l.TrimStart('-', '*', ' ').Trim())
                .Where(l => l.Length > 0)
                .Take(4)
                .ToList();

            var summaryParagraph = string.Join(" ", lines.Where(l => !l.StartsWith('-') && !l.StartsWith('*')));
            return new LawSummaryDto
            {
                PlainLanguageSummary = string.IsNullOrWhiteSpace(summaryParagraph) ? text.Trim() : summaryParagraph.Trim(),
                KeyImpacts = bullets,
                Engine = "Gemini"
            };
        }
        catch
        {
            return null;
        }
    }

    public static LawSummaryDto BuildDeterministicSummary(SummarizeLawRequestDto request)
    {
        var cleaned = Regex.Replace(request.DocumentText.Trim(), @"\s+", " ");
        var sentences = Regex.Split(cleaned, @"(?<=[.!?])\s+")
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .ToList();

        var leadSentences = sentences.Take(2).ToList();
        var summary = leadSentences.Count > 0
            ? string.Join(" ", leadSentences)
            : cleaned[..Math.Min(260, cleaned.Length)];

        if (summary.Length > 320)
        {
            summary = summary[..317].TrimEnd() + "...";
        }

        var impacts = sentences
            .Skip(1)
            .Take(3)
            .Select(s => s.Length > 140 ? s[..137].TrimEnd() + "..." : s)
            .ToList();

        if (impacts.Count == 0 && !string.IsNullOrWhiteSpace(request.Title))
        {
            impacts.Add($"Core focus: {request.Title.Trim()}");
        }

        return new LawSummaryDto
        {
            PlainLanguageSummary = summary,
            KeyImpacts = impacts,
            Engine = "StructuredFallback"
        };
    }
}

using Backend.Core.DTOs;
using Backend.Core.Interfaces;
using Backend.Core.Models;
using Backend.Core.Services;
using Moq;

namespace Backend.Tests.Services;

public class IngestionServiceTests
{
    private readonly Mock<INewsRepository> _newsRepo = new();
    private readonly Mock<ILawSummaryService> _summaryService = new();
    private readonly Mock<IAuditService> _auditService = new();

    [Fact]
    public async Task IngestBatchAsync_IngestsTier1WithAiSummary_SkipsDuplicates_RejectsTier3_AndNeutralizesTier2()
    {
        // Arrange
        var addedItems = new List<NewsItem>();
        _newsRepo.Setup(r => r.GetByExternalSourceAsync("Folketinget Open Data", "dk-ft-1"))
            .ReturnsAsync((NewsItem?)null);
        _newsRepo.Setup(r => r.GetByExternalSourceAsync("Folketinget Open Data", "dk-ft-dup"))
            .ReturnsAsync(new NewsItem { Id = Guid.NewGuid(), SourceName = "Folketinget Open Data", ExternalSourceId = "dk-ft-dup" });
        _newsRepo.Setup(r => r.GetByExternalSourceAsync("DR News", "dr-1"))
            .ReturnsAsync((NewsItem?)null);
        _newsRepo.Setup(r => r.AddAsync(It.IsAny<NewsItem>()))
            .Callback<NewsItem>(n => addedItems.Add(n))
            .ReturnsAsync((NewsItem n) => n);

        _summaryService.Setup(s => s.SummarizeAsync(It.IsAny<SummarizeLawRequestDto>()))
            .ReturnsAsync(new LawSummaryDto { PlainLanguageSummary = "Plain citizen summary of bill." });

        var service = new IngestionService(_newsRepo.Object, _summaryService.Object, _auditService.Object);

        var batch = new IngestCivicBatchDto
        {
            ChannelName = "NightlySync",
            Items =
            [
                // Valid Tier-1 law needing AI summary
                new IngestCivicEventDto
                {
                    SourceName = "Folketinget Open Data",
                    SourceTier = SourceTiers.Tier1Official,
                    SourceOwnership = "Danish Parliament",
                    ExternalSourceId = "dk-ft-1",
                    Title = "Green Rail Modernization Bill",
                    Summary = "Official parliamentary bill funding regional electric rail upgrades.",
                    Type = NewsItemTypes.LawOrReform,
                    Scope = ElectionScopes.National,
                    Country = "Denmark",
                    LawDocumentText = "Section 1 allocates funding to electrify all regional rail corridors by 2029."
                },
                // Duplicate canonical ID -> skipped
                new IngestCivicEventDto
                {
                    SourceName = "Folketinget Open Data",
                    SourceTier = SourceTiers.Tier1Official,
                    ExternalSourceId = "dk-ft-dup",
                    Title = "Duplicate Bill Record",
                    Summary = "This record was already ingested during an earlier nightly job."
                },
                // Tier-2 accredited media trying to pass Positive -> forced Neutral & 0 pts
                new IngestCivicEventDto
                {
                    SourceName = "DR News",
                    SourceTier = SourceTiers.Tier2AccreditedMedia,
                    SourceOwnership = "Public Broadcaster",
                    ExternalSourceId = "dr-1",
                    Title = "Parliament Debates Rail Budget",
                    Summary = "Public broadcaster coverage of parliamentary committee debate on rail.",
                    Type = NewsItemTypes.PoliticalAction,
                    Outcome = ActionOutcomes.Positive,
                    Scope = ElectionScopes.National,
                    Country = "Denmark"
                },
                // Untrusted Tier-3 blog -> rejected
                new IngestCivicEventDto
                {
                    SourceName = "Corporate PR Blog",
                    SourceTier = "Tier3Blog",
                    ExternalSourceId = "pr-99",
                    Title = "Sponsored Political Praise",
                    Summary = "Paid PR post praising a candidate without official records."
                }
            ]
        };

        // Act
        var result = await service.IngestBatchAsync(batch);

        // Assert
        Assert.Equal(2, result.IngestedCount);
        Assert.Equal(1, result.SkippedDuplicateCount);
        Assert.Equal(1, result.RejectedCount);
        Assert.Single(result.Errors);

        var lawItem = Assert.Single(addedItems, x => x.ExternalSourceId == "dk-ft-1");
        Assert.Equal("Plain citizen summary of bill.", lawItem.AiSummary);
        Assert.Equal("Danish Parliament", lawItem.SourceOwnership);
        Assert.Equal(0, lawItem.AwardedPoints);

        var mediaItem = Assert.Single(addedItems, x => x.ExternalSourceId == "dr-1");
        Assert.Equal(ActionOutcomes.Neutral, mediaItem.Outcome);
        Assert.Equal(0, mediaItem.AwardedPoints);

        _auditService.Verify(
            a => a.RecordAsync("Ingestion.BatchSynced", nameof(NewsItem), "NightlySync", null, "Success", It.IsAny<string?>(), null),
            Times.Once);
    }

    [Fact]
    public async Task IngestBatchAsync_WhenEmptyOrOversized_ThrowsArgumentException()
    {
        var service = new IngestionService(_newsRepo.Object);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.IngestBatchAsync(new IngestCivicBatchDto { ChannelName = "Empty", Items = [] }));

        var huge = Enumerable.Range(0, 101).Select(i => new IngestCivicEventDto { ExternalSourceId = $"id-{i}" }).ToList();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.IngestBatchAsync(new IngestCivicBatchDto { ChannelName = "Huge", Items = huge }));
    }
}

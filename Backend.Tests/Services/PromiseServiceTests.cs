using Backend.Core.DTOs;
using Backend.Core.Interfaces;
using Backend.Core.Models;
using Backend.Core.Services;
using Moq;

namespace Backend.Tests.Services;

public class PromiseServiceTests
{
    private readonly Mock<IPromiseRepository> _promiseRepoMock;
    private readonly Mock<ICandidateRepository> _candidateRepoMock;
    private readonly Mock<INewsRepository> _newsRepoMock;
    private readonly PromiseService _sut;

    public PromiseServiceTests()
    {
        _promiseRepoMock = new Mock<IPromiseRepository>();
        _candidateRepoMock = new Mock<ICandidateRepository>();
        _newsRepoMock = new Mock<INewsRepository>();
        _sut = new PromiseService(_promiseRepoMock.Object, _candidateRepoMock.Object, _newsRepoMock.Object);
    }

    [Fact]
    public async Task CreatePromiseAsync_WhenCandidateValid_CreatesProposedPromiseInUtc()
    {
        var userId = Guid.NewGuid();
        var candidate = new CandidateProfile { Id = Guid.NewGuid(), UserId = userId };
        _candidateRepoMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(candidate);
        _promiseRepoMock.Setup(r => r.AddAsync(It.IsAny<CandidatePromise>())).ReturnsAsync((CandidatePromise p) => p);

        var result = await _sut.CreatePromiseAsync(userId, new CreatePromiseDto
        {
            Title = "Cut transit fares by 20%",
            Details = "Lower monthly public transit passes for students and commuters.",
            Topic = "Climate Action",
            TargetDate = DateTime.UtcNow.AddMonths(6)
        });

        Assert.Equal(candidate.Id, result.CandidateProfileId);
        Assert.Equal(PromiseStatuses.Proposed, result.Status);
        Assert.Equal("Climate Action", result.Topic);
        Assert.Equal(DateTimeKind.Utc, result.CreatedAt.Kind);
    }

    [Fact]
    public async Task CreatePromiseAsync_EnforcesCandidateRequirementAndInputValidation()
    {
        var userId = Guid.NewGuid();
        _candidateRepoMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync((CandidateProfile?)null);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _sut.CreatePromiseAsync(userId, new CreatePromiseDto { Title = "Valid Title", Details = "Long enough details text." }));

        _candidateRepoMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(new CandidateProfile { Id = Guid.NewGuid(), UserId = userId });
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreatePromiseAsync(userId, new CreatePromiseDto { Title = "Hi", Details = "Long enough details text." }));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreatePromiseAsync(userId, new CreatePromiseDto { Title = "Valid Title", Details = "Too short" }));
    }

    [Fact]
    public async Task UpdatePromiseStatusAsync_FulfilledOrBroken_AppendsAuditAndLogsScoredNewsItem()
    {
        var userId = Guid.NewGuid();
        var candidate = new CandidateProfile { Id = Guid.NewGuid(), UserId = userId };
        var election = new Election { Id = Guid.NewGuid(), Title = "National 2027", Scope = ElectionScopes.National, Country = "Denmark" };
        var promise = new CandidatePromise
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidate.Id,
            CandidateProfile = candidate,
            ElectionId = election.Id,
            Election = election,
            Title = "Expand solar transit",
            Details = "Deploy 100 electric buses.",
            Status = PromiseStatuses.InProgress
        };

        _promiseRepoMock.Setup(r => r.GetTrackedByIdAsync(promise.Id)).ReturnsAsync(promise);
        _promiseRepoMock.Setup(r => r.UpdateWithHistoryAsync(promise, It.IsAny<PromiseStatusUpdate>()))
            .ReturnsAsync((CandidatePromise p, PromiseStatusUpdate u) =>
            {
                p.StatusHistory.Add(u);
                return p;
            });
        _newsRepoMock.Setup(r => r.AddAsync(It.IsAny<NewsItem>())).ReturnsAsync((NewsItem n) => n);

        var updated = await _sut.UpdatePromiseStatusAsync(userId, promise.Id, new UpdatePromiseStatusDto
        {
            NewStatus = "fulfilled",
            Rationale = "Municipal budget formally approved and 100 electric buses delivered.",
            EvidenceUrl = "https://example.gov/transit-bill"
        });

        Assert.Equal(PromiseStatuses.Fulfilled, updated.Status);
        Assert.Single(updated.StatusHistory);
        Assert.Equal(PromiseStatuses.InProgress, updated.StatusHistory[0].PreviousStatus);
        Assert.Equal("https://example.gov/transit-bill", updated.StatusHistory[0].EvidenceUrl);

        _newsRepoMock.Verify(r => r.AddAsync(It.Is<NewsItem>(n =>
            n.Type == NewsItemTypes.PromiseUpdate &&
            n.Outcome == ActionOutcomes.Positive &&
            n.AwardedPoints == 12 &&
            n.CandidateProfileId == candidate.Id)), Times.Once);
    }

    [Fact]
    public async Task UpdatePromiseStatusAsync_Broken_LogsNegativePoints_AndRejectsUnauthorizedOrInvalidTransitions()
    {
        var ownerId = Guid.NewGuid();
        var intruderId = Guid.NewGuid();
        var promise = new CandidatePromise
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = Guid.NewGuid(),
            CandidateProfile = new CandidateProfile { Id = Guid.NewGuid(), UserId = ownerId },
            Title = "No new fees",
            Status = PromiseStatuses.Proposed
        };

        _promiseRepoMock.Setup(r => r.GetTrackedByIdAsync(Guid.Empty)).ReturnsAsync((CandidatePromise?)null);
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _sut.UpdatePromiseStatusAsync(ownerId, Guid.Empty, new UpdatePromiseStatusDto { NewStatus = "Broken", Rationale = "Valid rationale text." }));

        _promiseRepoMock.Setup(r => r.GetTrackedByIdAsync(promise.Id)).ReturnsAsync(promise);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _sut.UpdatePromiseStatusAsync(intruderId, promise.Id, new UpdatePromiseStatusDto { NewStatus = "Broken", Rationale = "Valid rationale text." }));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.UpdatePromiseStatusAsync(ownerId, promise.Id, new UpdatePromiseStatusDto { NewStatus = "Unknown", Rationale = "Valid rationale text." }));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.UpdatePromiseStatusAsync(ownerId, promise.Id, new UpdatePromiseStatusDto { NewStatus = "Broken", Rationale = "Short" }));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.UpdatePromiseStatusAsync(ownerId, promise.Id, new UpdatePromiseStatusDto { NewStatus = "Proposed", Rationale = "Already proposed rationale." }));

        _promiseRepoMock.Setup(r => r.UpdateWithHistoryAsync(promise, It.IsAny<PromiseStatusUpdate>())).ReturnsAsync(promise);
        _newsRepoMock.Setup(r => r.AddAsync(It.IsAny<NewsItem>())).ReturnsAsync((NewsItem n) => n);

        await _sut.UpdatePromiseStatusAsync(ownerId, promise.Id, new UpdatePromiseStatusDto
        {
            NewStatus = "Broken",
            Rationale = "Voted to introduce new commuter surcharge."
        });

        _newsRepoMock.Verify(r => r.AddAsync(It.Is<NewsItem>(n =>
            n.Outcome == ActionOutcomes.Negative && n.AwardedPoints == -12)), Times.Once);
    }

    [Fact]
    public async Task GetMyPromisesAsync_AndGetCandidateScorecardAsync_ComputeCountsAndFulfillmentRatio()
    {
        var userId = Guid.NewGuid();
        var candId = Guid.NewGuid();
        _candidateRepoMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(new CandidateProfile { Id = candId, UserId = userId });
        _candidateRepoMock.Setup(r => r.GetByUserIdAsync(Guid.Empty)).ReturnsAsync((CandidateProfile?)null);

        _promiseRepoMock.Setup(r => r.GetByCandidateIdAsync(candId)).ReturnsAsync([
            new CandidatePromise { Id = Guid.NewGuid(), CandidateProfileId = candId, Title = "P1", Status = PromiseStatuses.Fulfilled },
            new CandidatePromise { Id = Guid.NewGuid(), CandidateProfileId = candId, Title = "P2", Status = PromiseStatuses.Fulfilled },
            new CandidatePromise { Id = Guid.NewGuid(), CandidateProfileId = candId, Title = "P3", Status = PromiseStatuses.InProgress },
            new CandidatePromise { Id = Guid.NewGuid(), CandidateProfileId = candId, Title = "P4", Status = PromiseStatuses.Broken }
        ]);
        _newsRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync([
            new NewsItem { CandidateProfileId = candId, Type = NewsItemTypes.PromiseUpdate, AwardedPoints = 12 },
            new NewsItem { CandidateProfileId = candId, Type = NewsItemTypes.PoliticalAction, AwardedPoints = 5 },
            new NewsItem { CandidateProfileId = candId, Type = NewsItemTypes.ElectionAnnouncement, AwardedPoints = 99 }
        ]);

        Assert.Empty(await _sut.GetMyPromisesAsync(Guid.Empty));
        Assert.Equal(4, (await _sut.GetMyPromisesAsync(userId)).Count());

        var scorecard = await _sut.GetCandidateScorecardAsync(candId);
        Assert.Equal(17, scorecard.TotalPoints);
        Assert.Equal(4, scorecard.TotalPromises);
        Assert.Equal(2, scorecard.FulfilledCount);
        Assert.Equal(1, scorecard.InProgressCount);
        Assert.Equal(1, scorecard.BrokenCount);
        Assert.Equal(66.7, scorecard.FulfillmentRatePercent);
        Assert.Equal(2, scorecard.RecentActions.Count);
    }
}

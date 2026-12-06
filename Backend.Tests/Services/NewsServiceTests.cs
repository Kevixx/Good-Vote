using Backend.Core.DTOs;
using Backend.Core.Interfaces;
using Backend.Core.Models;
using Backend.Core.Services;
using Moq;

namespace Backend.Tests.Services;

public class NewsServiceTests
{
    private readonly Mock<INewsRepository> _newsRepoMock;
    private readonly Mock<ICandidateRepository> _candidateRepoMock;
    private readonly Mock<IPartyRepository> _partyRepoMock;
    private readonly NewsService _sut;

    public NewsServiceTests()
    {
        _newsRepoMock = new Mock<INewsRepository>();
        _candidateRepoMock = new Mock<ICandidateRepository>();
        _partyRepoMock = new Mock<IPartyRepository>();
        _sut = new NewsService(_newsRepoMock.Object, _candidateRepoMock.Object, _partyRepoMock.Object);
    }

    [Fact]
    public async Task CreateNewsItemAsync_ElectionAnnouncement_AwardsZeroPoints()
    {
        var userId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        _newsRepoMock.Setup(r => r.AddAsync(It.IsAny<NewsItem>())).ReturnsAsync((NewsItem n) => n);

        var result = await _sut.CreateNewsItemAsync(userId, new CreateNewsItemDto
        {
            Title = "Municipal Election Dates Announced",
            Summary = "Official dates for the upcoming Copenhagen municipal election.",
            Type = NewsItemTypes.ElectionAnnouncement,
            Outcome = ActionOutcomes.Positive,
            Scope = "municipal",
            Country = "Denmark",
            City = "Copenhagen",
            CandidateProfileId = candidateId,
            IsRelevantToPromise = true
        });

        Assert.Equal(0, result.BasePoints);
        Assert.Equal(1, result.PromiseMultiplier);
        Assert.Equal(0, result.AwardedPoints);
        Assert.Equal(ElectionScopes.Municipal, result.Scope);
    }

    [Theory]
    [InlineData(NewsItemTypes.PoliticalAction, ActionOutcomes.Positive, false, 5, 1, 5)]
    [InlineData(NewsItemTypes.PoliticalAction, ActionOutcomes.Negative, false, -5, 1, -5)]
    [InlineData(NewsItemTypes.PoliticalAction, ActionOutcomes.Neutral, false, 0, 1, 0)]
    [InlineData(NewsItemTypes.PoliticalAction, ActionOutcomes.Positive, true, 5, 2, 10)]
    [InlineData(NewsItemTypes.PoliticalAction, ActionOutcomes.Negative, true, -5, 2, -10)]
    [InlineData(NewsItemTypes.PromiseUpdate, ActionOutcomes.Positive, false, 6, 2, 12)]
    [InlineData(NewsItemTypes.PromiseUpdate, ActionOutcomes.Negative, true, -6, 2, -12)]
    public async Task CreateNewsItemAsync_PoliticalActionsAndPromises_CalculateDeterministicPoints(
        string type,
        string outcome,
        bool isRelevant,
        int expectedBase,
        int expectedMult,
        int expectedTotal)
    {
        var candidateId = Guid.NewGuid();
        _newsRepoMock.Setup(r => r.AddAsync(It.IsAny<NewsItem>())).ReturnsAsync((NewsItem n) => n);

        var result = await _sut.CreateNewsItemAsync(Guid.NewGuid(), new CreateNewsItemDto
        {
            Title = "Passed Clean Transit Bill",
            Summary = "Voted in favor of expanding zero-emission public transit funding.",
            Type = type,
            Outcome = outcome,
            Scope = ElectionScopes.National,
            Country = "Denmark",
            CandidateProfileId = candidateId,
            IsRelevantToPromise = isRelevant,
            PromiseReference = "Expand clean transit by 2027"
        });

        Assert.Equal(expectedBase, result.BasePoints);
        Assert.Equal(expectedMult, result.PromiseMultiplier);
        Assert.Equal(expectedTotal, result.AwardedPoints);
    }

    [Fact]
    public async Task CreateNewsItemAsync_ValidatesInputAndRejectsInvalidValues()
    {
        var userId = Guid.NewGuid();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreateNewsItemAsync(userId, new CreateNewsItemDto { Title = "Hi", Summary = "Long enough summary text." }));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreateNewsItemAsync(userId, new CreateNewsItemDto { Title = "Valid Title", Summary = "Too short" }));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreateNewsItemAsync(userId, new CreateNewsItemDto { Title = "Valid Title", Summary = "Long enough summary text.", Type = "Gossip" }));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreateNewsItemAsync(userId, new CreateNewsItemDto { Title = "Valid Title", Summary = "Long enough summary text.", Outcome = "Unknown" }));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreateNewsItemAsync(userId, new CreateNewsItemDto { Title = "Valid Title", Summary = "Long enough summary text.", Scope = "Mars" }));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreateNewsItemAsync(userId, new CreateNewsItemDto
            {
                Title = "Valid Title",
                Summary = "Long enough summary text.",
                Type = NewsItemTypes.PromiseUpdate,
                CandidateProfileId = null
            }));
    }

    [Fact]
    public async Task GetNewsAsync_FiltersByLocationTypeCandidateElectionAndPromiseRelevance()
    {
        var candId = Guid.NewGuid();
        var electionId = Guid.NewGuid();
        var item1 = new NewsItem
        {
            Id = Guid.NewGuid(),
            Title = "Copenhagen Climate Vote",
            Summary = "Passed municipal solar plan.",
            Type = NewsItemTypes.PoliticalAction,
            Scope = ElectionScopes.Municipal,
            Country = "Denmark",
            Region = "Capital Region",
            City = "Copenhagen",
            IsRelevantToPromise = true,
            CandidateProfileId = candId,
            CandidateProfile = new CandidateProfile { Id = candId, FirstName = "Ada", LastName = "Lovelace" },
            ElectionId = electionId,
            Election = new Election { Id = electionId, Title = "Copenhagen 2027" }
        };
        var item2 = new NewsItem
        {
            Id = Guid.NewGuid(),
            Title = "EU Parliament Election Notice",
            Summary = "EU-wide election registration opens.",
            Type = NewsItemTypes.ElectionAnnouncement,
            Scope = ElectionScopes.Supranational,
            Country = "EU",
            IsRelevantToPromise = false
        };

        _newsRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync([item1, item2]);

        var all = (await _sut.GetNewsAsync()).ToList();
        var filtered = (await _sut.GetNewsAsync(new NewsFilterDto
        {
            Scope = "Municipal",
            Country = "denmark",
            Region = "capital",
            City = "copen",
            Type = NewsItemTypes.PoliticalAction,
            CandidateProfileId = candId,
            ElectionId = electionId,
            PromiseRelevantOnly = true
        })).ToList();

        Assert.Equal(2, all.Count);
        Assert.Single(filtered);
        Assert.Equal("Ada Lovelace", filtered[0].CandidateName);
        Assert.Equal("Copenhagen 2027", filtered[0].ElectionTitle);
    }

    [Fact]
    public async Task GetScoreboardAsync_DerivesPartyScoresStrictlyFromMemberCandidateScores()
    {
        var partyA = new PoliticalParty { Id = Guid.NewGuid(), Name = "Civic Party" };
        var partyEmpty = new PoliticalParty { Id = Guid.NewGuid(), Name = "New Party" };
        var cand1 = new CandidateProfile { Id = Guid.NewGuid(), FirstName = "Ada", LastName = "Lovelace", Parties = [partyA] };
        var cand2 = new CandidateProfile { Id = Guid.NewGuid(), FirstName = "Alan", LastName = "Turing", Parties = [partyA] };

        _candidateRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync([cand1, cand2]);
        _partyRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync([partyA, partyEmpty]);
        _newsRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync([
            new NewsItem
            {
                Type = NewsItemTypes.PromiseUpdate,
                CandidateProfileId = cand1.Id,
                IsRelevantToPromise = true,
                AwardedPoints = 12
            },
            new NewsItem
            {
                Type = NewsItemTypes.PoliticalAction,
                CandidateProfileId = cand2.Id,
                IsRelevantToPromise = false,
                AwardedPoints = 5
            },
            // ElectionAnnouncement must NEVER count toward candidate or party score
            new NewsItem
            {
                Type = NewsItemTypes.ElectionAnnouncement,
                CandidateProfileId = cand1.Id,
                AwardedPoints = 99
            }
        ]);

        var scoreboard = await _sut.GetScoreboardAsync();

        Assert.Equal(2, scoreboard.Candidates.Count);
        Assert.Equal("Ada Lovelace", scoreboard.Candidates[0].CandidateName);
        Assert.Equal(12, scoreboard.Candidates[0].TotalPoints);
        Assert.Equal(1, scoreboard.Candidates[0].PromiseRelevantActionsCount);
        Assert.Equal(5, scoreboard.Candidates[1].TotalPoints);

        // Party score strictly sums members (12 + 5 = 17) and averages (8.5)
        var civicPartyScore = scoreboard.Parties.Single(p => p.PartyId == partyA.Id);
        Assert.Equal(2, civicPartyScore.MemberCount);
        Assert.Equal(17, civicPartyScore.TotalPoints);
        Assert.Equal(8.5, civicPartyScore.AveragePointsPerMember);

        var emptyPartyScore = scoreboard.Parties.Single(p => p.PartyId == partyEmpty.Id);
        Assert.Equal(0, emptyPartyScore.MemberCount);
        Assert.Equal(0, emptyPartyScore.TotalPoints);
        Assert.Equal(0.0, emptyPartyScore.AveragePointsPerMember);
    }

    [Fact]
    public async Task CreateNewsItemAsync_LawOrReform_AutoSummarizesAndScoresMultipleAttachedPoliticians()
    {
        var summaryMock = new Mock<ILawSummaryService>();
        summaryMock.Setup(s => s.SummarizeAsync(It.IsAny<SummarizeLawRequestDto>()))
            .ReturnsAsync(new LawSummaryDto { PlainLanguageSummary = "Plain summary of the transit law." });

        var sut = new NewsService(_newsRepoMock.Object, _candidateRepoMock.Object, _partyRepoMock.Object, summaryMock.Object);
        var sponsorId = Guid.NewGuid();
        var voterId = Guid.NewGuid();
        var abstainerId = Guid.NewGuid();

        _newsRepoMock.Setup(r => r.AddAsync(It.IsAny<NewsItem>())).ReturnsAsync((NewsItem n) => n);

        var result = await sut.CreateNewsItemAsync(Guid.NewGuid(), new CreateNewsItemDto
        {
            Title = "Clean Transit Reform Act",
            Summary = "Municipal transit modernization bill passed.",
            Type = NewsItemTypes.LawOrReform,
            Scope = ElectionScopes.National,
            LawDocumentText = "This law replaces diesel buses with electric fleets across major cities by 2029.",
            PoliticianAttachments =
            [
                new AttachPoliticianToLawDto { CandidateProfileId = sponsorId, Role = LawAttachmentRoles.Sponsored, Outcome = ActionOutcomes.Positive, IsRelevantToPromise = true },
                new AttachPoliticianToLawDto { CandidateProfileId = voterId, Role = LawAttachmentRoles.VotedAgainst, Outcome = ActionOutcomes.Negative, IsRelevantToPromise = false },
                new AttachPoliticianToLawDto { CandidateProfileId = abstainerId, Role = LawAttachmentRoles.Abstained, Outcome = ActionOutcomes.Positive, IsRelevantToPromise = true }
            ]
        });

        Assert.Equal("Plain summary of the transit law.", result.AiSummary);
        Assert.Equal(3, result.PoliticianAttachments.Count);
        Assert.Equal(16, result.PoliticianAttachments.Single(a => a.CandidateProfileId == sponsorId).AwardedPoints);
        Assert.Equal(-5, result.PoliticianAttachments.Single(a => a.CandidateProfileId == voterId).AwardedPoints);
        Assert.Equal(0, result.PoliticianAttachments.Single(a => a.CandidateProfileId == abstainerId).AwardedPoints);
    }

    [Fact]
    public async Task ReactToNewsItemAsync_EnforcesVerifiedCandidateAntiSelfVotingAndToggleWithBoundedCap()
    {
        var verifierUserId = Guid.NewGuid();
        var verifierCandidate = new CandidateProfile { Id = Guid.NewGuid(), UserId = verifierUserId };
        var subjectCandidateId = Guid.NewGuid();
        var newsId = Guid.NewGuid();

        var item = new NewsItem
        {
            Id = newsId,
            Title = "School Grant Vote",
            Summary = "Voted for public school science grants.",
            Type = NewsItemTypes.PoliticalAction,
            CandidateProfileId = subjectCandidateId,
            AwardedPoints = 5
        };

        // Non-candidate rejected
        _candidateRepoMock.Setup(r => r.GetByUserIdAsync(Guid.Empty)).ReturnsAsync((CandidateProfile?)null);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _sut.ReactToNewsItemAsync(Guid.Empty, newsId, new ReactToNewsItemDto { ReactionType = ReactionTypes.Support }));

        // Self-voting rejected
        var subjectUserId = Guid.NewGuid();
        _candidateRepoMock.Setup(r => r.GetByUserIdAsync(subjectUserId)).ReturnsAsync(new CandidateProfile { Id = subjectCandidateId, UserId = subjectUserId });
        _newsRepoMock.Setup(r => r.GetTrackedByIdAsync(newsId)).ReturnsAsync(item);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _sut.ReactToNewsItemAsync(subjectUserId, newsId, new ReactToNewsItemDto { ReactionType = ReactionTypes.Support }));

        // Valid verified candidate support adds +1 peer point
        _candidateRepoMock.Setup(r => r.GetByUserIdAsync(verifierUserId)).ReturnsAsync(verifierCandidate);
        _newsRepoMock.Setup(r => r.SaveReactionAsync(newsId, null, It.IsAny<NewsItemReaction>(), false))
            .ReturnsAsync((Guid _, NewsItemReaction? _, NewsItemReaction? r, bool _) =>
            {
                item.Reactions.Add(r!);
                return item;
            });

        var supported = await _sut.ReactToNewsItemAsync(verifierUserId, newsId, new ReactToNewsItemDto { ReactionType = ReactionTypes.Support });
        Assert.Equal(1, supported.SupportCount);
        Assert.Equal(1, supported.PeerVerificationPoints);
        Assert.Equal(6, supported.EffectivePoints);

        // Clamping check (+7 supports -> capped at +5)
        Assert.Equal(5, AccountabilityScoring.CalculatePeerReactionPoints(7, 0));
        Assert.Equal(-5, AccountabilityScoring.CalculatePeerReactionPoints(0, 9));
    }
}

using Backend.Core.Models;
using Backend.Infrastructure.Database.Repositories;

namespace Backend.Tests.Repositories;

public class NewsRepositoryTests
{
    [Fact]
    public async Task AddAsync_GetByIdAsync_AndGetAllAsync_PersistsWithCandidateAndElectionLinksAsNoTracking()
    {
        using var db = new SqliteTestDatabase();
        var candidateId = Guid.NewGuid();
        var electionId = Guid.NewGuid();

        await using (var seedCtx = db.CreateContext())
        {
            seedCtx.CandidateProfiles.Add(new CandidateProfile
            {
                Id = candidateId,
                UserId = Guid.NewGuid(),
                FirstName = "Ada",
                LastName = "Lovelace",
                Agenda = "Open science"
            });
            seedCtx.Elections.Add(new Election
            {
                Id = electionId,
                Title = "National Election 2027",
                Description = "Parliament vote",
                Scope = ElectionScopes.National,
                StartDate = DateTime.UtcNow.AddDays(10),
                EndDate = DateTime.UtcNow.AddDays(11),
                CreatedByUserId = Guid.NewGuid()
            });
            await seedCtx.SaveChangesAsync();
        }

        var item = new NewsItem
        {
            Id = Guid.NewGuid(),
            Title = "Education Funding Bill Passed",
            Summary = "Candidate voted to increase public school science grants.",
            Type = NewsItemTypes.PromiseUpdate,
            Outcome = ActionOutcomes.Positive,
            Scope = ElectionScopes.National,
            Country = "Denmark",
            IsRelevantToPromise = true,
            BasePoints = 6,
            PromiseMultiplier = 2,
            AwardedPoints = 12,
            CandidateProfileId = candidateId,
            ElectionId = electionId,
            CreatedByUserId = Guid.NewGuid(),
            PublishedAt = DateTime.UtcNow
        };

        await using (var writeCtx = db.CreateContext())
        {
            var saved = await new NewsRepository(writeCtx).AddAsync(item);
            Assert.NotNull(saved.CandidateProfile);
            Assert.Equal("Ada", saved.CandidateProfile!.FirstName);
            Assert.Equal("National Election 2027", saved.Election!.Title);
        }

        await using var readCtx = db.CreateContext();
        var readRepo = new NewsRepository(readCtx);
        var byId = await readRepo.GetByIdAsync(item.Id);
        var all = (await readRepo.GetAllAsync()).ToList();

        Assert.NotNull(byId);
        Assert.Equal(12, byId.AwardedPoints);
        Assert.Single(all);
        Assert.Empty(readCtx.ChangeTracker.Entries());
    }

    [Fact]
    public async Task SaveReactionAsync_PersistsAndTogglesVerifiedCandidateReactions()
    {
        using var db = new SqliteTestDatabase();
        var verifierId = Guid.NewGuid();
        var newsId = Guid.NewGuid();

        await using (var seedCtx = db.CreateContext())
        {
            seedCtx.CandidateProfiles.Add(new CandidateProfile
            {
                Id = verifierId,
                UserId = Guid.NewGuid(),
                FirstName = "Alan",
                LastName = "Turing",
                Agenda = "Open oversight"
            });
            seedCtx.NewsItems.Add(new NewsItem
            {
                Id = newsId,
                Title = "Transit Law",
                Summary = "Clean transit reform passed.",
                Type = NewsItemTypes.LawOrReform,
                Scope = ElectionScopes.National,
                CreatedByUserId = Guid.NewGuid()
            });
            await seedCtx.SaveChangesAsync();
        }

        await using (var addCtx = db.CreateContext())
        {
            var repo = new NewsRepository(addCtx);
            var added = await repo.SaveReactionAsync(newsId, null, new NewsItemReaction
            {
                Id = Guid.NewGuid(),
                NewsItemId = newsId,
                CandidateProfileId = verifierId,
                ReactionType = ReactionTypes.Support
            }, removeExisting: false);

            Assert.Single(added.Reactions);
        }

        await using (var removeCtx = db.CreateContext())
        {
            var repo = new NewsRepository(removeCtx);
            var tracked = await repo.GetTrackedByIdAsync(newsId);
            Assert.NotNull(tracked);
            var removed = await repo.SaveReactionAsync(newsId, tracked.Reactions[0], null, removeExisting: true);
            Assert.Empty(removed.Reactions);
        }
    }
}

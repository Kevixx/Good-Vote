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
}

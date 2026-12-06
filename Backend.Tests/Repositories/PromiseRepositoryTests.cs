using Backend.Core.Models;
using Backend.Infrastructure.Database.Repositories;

namespace Backend.Tests.Repositories;

public class PromiseRepositoryTests
{
    [Fact]
    public async Task AddAsync_GetByCandidateIdAsync_AndUpdateWithHistoryAsync_PersistAppendOnlyHistory()
    {
        using var db = new SqliteTestDatabase();
        var candidateId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await using (var seedCtx = db.CreateContext())
        {
            seedCtx.CandidateProfiles.Add(new CandidateProfile
            {
                Id = candidateId,
                UserId = userId,
                FirstName = "Ada",
                LastName = "Lovelace",
                Agenda = "Open science"
            });
            await seedCtx.SaveChangesAsync();
        }

        var promise = new CandidatePromise
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateId,
            Title = "Publish open municipal data",
            Details = "Release monthly spending CSVs.",
            Topic = "Anti-Corruption",
            Status = PromiseStatuses.Proposed
        };

        await using (var writeCtx = db.CreateContext())
        {
            var saved = await new PromiseRepository(writeCtx).AddAsync(promise);
            Assert.Equal(PromiseStatuses.Proposed, saved.Status);
        }

        await using (var updateCtx = db.CreateContext())
        {
            var repo = new PromiseRepository(updateCtx);
            var tracked = await repo.GetTrackedByIdAsync(promise.Id);
            Assert.NotNull(tracked);

            tracked.Status = PromiseStatuses.Fulfilled;
            var update = new PromiseStatusUpdate
            {
                Id = Guid.NewGuid(),
                CandidatePromiseId = tracked.Id,
                PreviousStatus = PromiseStatuses.Proposed,
                NewStatus = PromiseStatuses.Fulfilled,
                Rationale = "Open data portal launched.",
                EvidenceUrl = "https://data.example.gov",
                UpdatedByUserId = userId,
                ChangedAt = DateTime.UtcNow
            };

            var reloaded = await repo.UpdateWithHistoryAsync(tracked, update);
            Assert.Equal(PromiseStatuses.Fulfilled, reloaded.Status);
            Assert.Single(reloaded.StatusHistory);
        }

        await using var readCtx = db.CreateContext();
        var list = (await new PromiseRepository(readCtx).GetByCandidateIdAsync(candidateId)).ToList();
        Assert.Single(list);
        Assert.Single(list[0].StatusHistory);
        Assert.Empty(readCtx.ChangeTracker.Entries());
    }
}

using Backend.Core.Models;
using Backend.Infrastructure.Database.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Backend.Tests.Repositories;

public class CandidateRepositoryTests
{
    [Fact]
    public async Task AddAsync_PersistsProfileAndLinksExistingPartiesWithoutDuplicatingParties()
    {
        using var db = new SqliteTestDatabase();
        var partyId = Guid.NewGuid();

        await using (var seedCtx = db.CreateContext())
        {
            seedCtx.PoliticalParties.Add(new PoliticalParty
            {
                Id = partyId,
                Name = "Open Civic Party",
                Description = "Transparent local governance",
                FounderCandidateId = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow
            });
            await seedCtx.SaveChangesAsync();
        }

        var profile = new CandidateProfile
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            FirstName = "Ada",
            LastName = "Lovelace",
            Bio = "Mathematician",
            Agenda = "Open science policy",
            KeyWords = ["Science", "Education"],
            Parties = [new PoliticalParty { Id = partyId }]
        };

        await using (var writeCtx = db.CreateContext())
        {
            var repo = new CandidateRepository(writeCtx);
            await repo.AddAsync(profile);
        }

        await using (var readCtx = db.CreateContext())
        {
            var repo = new CandidateRepository(readCtx);
            var loaded = await repo.GetByUserIdAsync(profile.UserId);

            Assert.NotNull(loaded);
            Assert.Equal("Ada", loaded.FirstName);
            Assert.Single(loaded.Parties);
            Assert.Equal(partyId, loaded.Parties[0].Id);
            Assert.Equal(1, await readCtx.PoliticalParties.CountAsync());
            Assert.Empty(readCtx.ChangeTracker.Entries()); // Verifies AsNoTracking
        }
    }

    [Fact]
    public async Task AddAsync_DuplicateUserId_ThrowsDbUpdateException()
    {
        using var db = new SqliteTestDatabase();
        var sharedUserId = Guid.NewGuid();

        await using (var ctx1 = db.CreateContext())
        {
            var repo = new CandidateRepository(ctx1);
            await repo.AddAsync(new CandidateProfile
            {
                Id = Guid.NewGuid(),
                UserId = sharedUserId,
                FirstName = "First",
                LastName = "Candidate",
                Agenda = "Agenda 1"
            });
        }

        await using var ctx2 = db.CreateContext();
        var repo2 = new CandidateRepository(ctx2);

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            repo2.AddAsync(new CandidateProfile
            {
                Id = Guid.NewGuid(),
                UserId = sharedUserId,
                FirstName = "Duplicate",
                LastName = "Candidate",
                Agenda = "Agenda 2"
            }));
    }

    [Fact]
    public async Task GetProfileByIdAsync_GetAllAsync_AndGetCandidateIdByUserIdAsync_WorkAsNoTracking()
    {
        using var db = new SqliteTestDatabase();
        var profile = new CandidateProfile
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            FirstName = "Alan",
            LastName = "Turing",
            Agenda = "Digital rights"
        };

        await using (var writeCtx = db.CreateContext())
        {
            var repo = new CandidateRepository(writeCtx);
            await repo.AddAsync(profile);
        }

        await using var readCtx = db.CreateContext();
        var readRepo = new CandidateRepository(readCtx);

        var byId = await readRepo.GetProfileByIdAsync(profile.Id);
        var all = (await readRepo.GetAllAsync()).ToList();
        var candidateId = await readRepo.GetCandidateIdByUserIdAsync(profile.UserId);
        var missingId = await readRepo.GetCandidateIdByUserIdAsync(Guid.NewGuid());

        Assert.NotNull(byId);
        Assert.Equal("Alan", byId.FirstName);
        Assert.Single(all);
        Assert.Equal(profile.Id, candidateId);
        Assert.Null(missingId);
        Assert.Empty(readCtx.ChangeTracker.Entries());
    }

    [Fact]
    public async Task GetTrackedByUserIdAsync_UpdateAsync_AndDeleteAsync_PersistChanges()
    {
        using var db = new SqliteTestDatabase();
        var userId = Guid.NewGuid();
        var profile = new CandidateProfile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FirstName = "Original",
            LastName = "Name",
            Agenda = "Original agenda"
        };

        await using (var writeCtx = db.CreateContext())
        {
            var repo = new CandidateRepository(writeCtx);
            await repo.AddAsync(profile);
        }

        await using (var updateCtx = db.CreateContext())
        {
            var repo = new CandidateRepository(updateCtx);
            var tracked = await repo.GetTrackedByUserIdAsync(userId);
            Assert.NotNull(tracked);

            tracked.FirstName = "Updated";
            await repo.UpdateAsync(tracked);
        }

        await using (var verifyCtx = db.CreateContext())
        {
            var repo = new CandidateRepository(verifyCtx);
            var reloaded = await repo.GetByUserIdAsync(userId);
            Assert.NotNull(reloaded);
            Assert.Equal("Updated", reloaded.FirstName);
        }

        await using (var deleteCtx = db.CreateContext())
        {
            var repo = new CandidateRepository(deleteCtx);
            var toDelete = await repo.GetByUserIdAsync(userId);
            Assert.NotNull(toDelete);
            await repo.DeleteAsync(toDelete);
        }

        await using (var finalCtx = db.CreateContext())
        {
            var repo = new CandidateRepository(finalCtx);
            Assert.Null(await repo.GetByUserIdAsync(userId));
        }
    }
}

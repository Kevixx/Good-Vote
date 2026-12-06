using Backend.Core.Models;
using Backend.Infrastructure.Database.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Backend.Tests.Repositories;

public class CandidateRepositoryTests
{
    [Fact]
    public async Task AddAsync_PersistsProfileBeliefsPartiesAndElectionRegistrationsWithoutDuplicatingParties()
    {
        using var db = new SqliteTestDatabase();
        var partyId = Guid.NewGuid();
        var electionId = Guid.NewGuid();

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
            seedCtx.Elections.Add(new Election
            {
                Id = electionId,
                Title = "EU Parliament 2029",
                Description = "European Parliament election",
                Scope = ElectionScopes.Supranational,
                Positions = ["EU Parliament"],
                StartDate = DateTime.UtcNow.AddDays(30),
                EndDate = DateTime.UtcNow.AddDays(33),
                CreatedByUserId = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow
            });
            await seedCtx.SaveChangesAsync();
        }

        var profileId = Guid.NewGuid();
        var profile = new CandidateProfile
        {
            Id = profileId,
            UserId = Guid.NewGuid(),
            FirstName = "Ada",
            LastName = "Lovelace",
            Bio = "Mathematician",
            Agenda = "Open science policy",
            KeyWords = ["Science", "Education"],
            Beliefs = ["Climate Action", "Digital Rights"],
            Parties = [new PoliticalParty { Id = partyId }],
            ElectionRegistrations =
            [
                new CandidateElection
                {
                    Id = Guid.NewGuid(),
                    CandidateProfileId = profileId,
                    ElectionId = electionId,
                    Position = "EU Parliament",
                    RegisteredAt = DateTime.UtcNow
                }
            ]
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
            Assert.Equal(["Climate Action", "Digital Rights"], loaded.Beliefs);
            Assert.Single(loaded.Parties);
            Assert.Single(loaded.ElectionRegistrations);
            Assert.Equal("EU Parliament 2029", loaded.ElectionRegistrations[0].Election.Title);
            Assert.Equal(1, await readCtx.PoliticalParties.CountAsync());
            Assert.Empty(readCtx.ChangeTracker.Entries());
        }
    }

    [Fact]
    public async Task AddAsync_DuplicateUserId_ThrowsDbUpdateException()
    {
        using var db = new SqliteTestDatabase();
        var sharedUserId = Guid.NewGuid();

        await using (var ctx1 = db.CreateContext())
        {
            await new CandidateRepository(ctx1).AddAsync(new CandidateProfile
            {
                Id = Guid.NewGuid(),
                UserId = sharedUserId,
                FirstName = "First",
                LastName = "Candidate",
                Agenda = "Agenda 1"
            });
        }

        await using var ctx2 = db.CreateContext();
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            new CandidateRepository(ctx2).AddAsync(new CandidateProfile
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
            await new CandidateRepository(writeCtx).AddAsync(profile);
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
    public async Task GetTrackedByUserIdAsync_UpdateAsync_WithExistingAndNewParty_AndDeleteAsync_PersistChanges()
    {
        using var db = new SqliteTestDatabase();
        var party1Id = Guid.NewGuid();
        var party2Id = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await using (var seedCtx = db.CreateContext())
        {
            seedCtx.PoliticalParties.AddRange(
                new PoliticalParty { Id = party1Id, Name = "Party One", Description = "Desc 1", FounderCandidateId = Guid.NewGuid() },
                new PoliticalParty { Id = party2Id, Name = "Party Two", Description = "Desc 2", FounderCandidateId = Guid.NewGuid() });
            await seedCtx.SaveChangesAsync();
        }

        var profile = new CandidateProfile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FirstName = "Original",
            LastName = "Name",
            Agenda = "Original agenda",
            Parties = [new PoliticalParty { Id = party1Id }]
        };

        await using (var writeCtx = db.CreateContext())
        {
            await new CandidateRepository(writeCtx).AddAsync(profile);
        }

        await using (var updateCtx = db.CreateContext())
        {
            var repo = new CandidateRepository(updateCtx);
            var tracked = await repo.GetTrackedByUserIdAsync(userId);
            Assert.NotNull(tracked);

            tracked.FirstName = "Updated";
            tracked.Beliefs = ["Climate Action", "Education"];
            tracked.Parties.Clear();
            tracked.Parties.Add(new PoliticalParty { Id = party1Id });
            tracked.Parties.Add(new PoliticalParty { Id = party2Id });
            await repo.UpdateAsync(tracked);
        }

        await using (var verifyCtx = db.CreateContext())
        {
            var reloaded = await new CandidateRepository(verifyCtx).GetByUserIdAsync(userId);
            Assert.NotNull(reloaded);
            Assert.Equal("Updated", reloaded.FirstName);
            Assert.Equal(["Climate Action", "Education"], reloaded.Beliefs);
            Assert.Equal(2, reloaded.Parties.Count);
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
            Assert.Null(await new CandidateRepository(finalCtx).GetByUserIdAsync(userId));
        }
    }
}

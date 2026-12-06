using Backend.Core.Models;
using Backend.Infrastructure.Database.Repositories;

namespace Backend.Tests.Repositories;

public class PartyRepositoryTests
{
    [Fact]
    public async Task AddAsync_GetByIdAsync_AndGetAllAsync_PersistsAndReadsOrderedAsNoTracking()
    {
        using var db = new SqliteTestDatabase();
        var partyB = new PoliticalParty
        {
            Id = Guid.NewGuid(),
            Name = "Green Alliance",
            Description = "Climate and local resilience.",
            FounderCandidateId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };
        var partyA = new PoliticalParty
        {
            Id = Guid.NewGuid(),
            Name = "Civic Reformers",
            Description = "Public accountability and fair representation.",
            FounderCandidateId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };

        await using (var writeCtx = db.CreateContext())
        {
            var repo = new PartyRepository(writeCtx);
            await repo.AddAsync(partyB);
            await repo.AddAsync(partyA);
        }

        await using var readCtx = db.CreateContext();
        var readRepo = new PartyRepository(readCtx);

        var loaded = await readRepo.GetByIdAsync(partyA.Id);
        var missing = await readRepo.GetByIdAsync(Guid.NewGuid());
        var all = (await readRepo.GetAllAsync()).ToList();

        Assert.NotNull(loaded);
        Assert.Equal("Civic Reformers", loaded.Name);
        Assert.Null(missing);
        Assert.Equal(["Civic Reformers", "Green Alliance"], all.Select(p => p.Name));
        Assert.Empty(readCtx.ChangeTracker.Entries());
    }
}

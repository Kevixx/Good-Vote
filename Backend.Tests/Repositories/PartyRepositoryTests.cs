using Backend.Core.Models;
using Backend.Infrastructure.Database.Repositories;

namespace Backend.Tests.Repositories;

public class PartyRepositoryTests
{
    [Fact]
    public async Task AddAsync_AndGetByIdAsync_PersistsAndReadsAsNoTracking()
    {
        using var db = new SqliteTestDatabase();
        var party = new PoliticalParty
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
            var saved = await repo.AddAsync(party);
            Assert.Equal(party.Id, saved.Id);
        }

        await using var readCtx = db.CreateContext();
        var readRepo = new PartyRepository(readCtx);

        var loaded = await readRepo.GetByIdAsync(party.Id);
        var missing = await readRepo.GetByIdAsync(Guid.NewGuid());

        Assert.NotNull(loaded);
        Assert.Equal("Civic Reformers", loaded.Name);
        Assert.Null(missing);
        Assert.Empty(readCtx.ChangeTracker.Entries());
    }
}

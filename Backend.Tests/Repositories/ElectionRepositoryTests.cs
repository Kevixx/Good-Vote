using Backend.Core.Models;
using Backend.Infrastructure.Database.Repositories;

namespace Backend.Tests.Repositories;

public class ElectionRepositoryTests
{
    [Fact]
    public async Task AddAsync_AndGetByIdAsync_PersistsAndReadsAsNoTracking()
    {
        using var db = new SqliteTestDatabase();
        var election = new Election
        {
            Id = Guid.NewGuid(),
            Title = "National Assembly Election",
            Description = "Scheduled general election.",
            StartDate = DateTime.UtcNow.AddDays(14),
            EndDate = DateTime.UtcNow.AddDays(15),
            CreatedByUserId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };

        await using (var writeCtx = db.CreateContext())
        {
            var repo = new ElectionRepository(writeCtx);
            var saved = await repo.AddAsync(election);
            Assert.Equal(election.Id, saved.Id);
        }

        await using var readCtx = db.CreateContext();
        var readRepo = new ElectionRepository(readCtx);

        var loaded = await readRepo.GetByIdAsync(election.Id);
        var missing = await readRepo.GetByIdAsync(Guid.NewGuid());

        Assert.NotNull(loaded);
        Assert.Equal("National Assembly Election", loaded.Title);
        Assert.Null(missing);
        Assert.Empty(readCtx.ChangeTracker.Entries());
    }
}

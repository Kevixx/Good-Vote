using Backend.Core.Models;
using Backend.Infrastructure.Database.Repositories;

namespace Backend.Tests.Repositories;

public class ElectionRepositoryTests
{
    [Fact]
    public async Task AddAsync_GetByIdAsync_AndGetAllAsync_FilterByScopeAndCountryAsNoTracking()
    {
        using var db = new SqliteTestDatabase();
        var nationalElection = new Election
        {
            Id = Guid.NewGuid(),
            Title = "National Assembly Election",
            Description = "Scheduled general election.",
            Scope = ElectionScopes.National,
            Country = "Denmark",
            Positions = ["Parliament", "Prime Minister"],
            StartDate = DateTime.UtcNow.AddDays(14),
            EndDate = DateTime.UtcNow.AddDays(15),
            CreatedByUserId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };
        var cityElection = new Election
        {
            Id = Guid.NewGuid(),
            Title = "Copenhagen City Council",
            Description = "Municipal vote.",
            Scope = ElectionScopes.Municipal,
            Country = "Denmark",
            City = "Copenhagen",
            Positions = ["Mayor", "City Council"],
            StartDate = DateTime.UtcNow.AddDays(7),
            EndDate = DateTime.UtcNow.AddDays(8),
            CreatedByUserId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };

        await using (var writeCtx = db.CreateContext())
        {
            var repo = new ElectionRepository(writeCtx);
            await repo.AddAsync(nationalElection);
            await repo.AddAsync(cityElection);
        }

        await using var readCtx = db.CreateContext();
        var readRepo = new ElectionRepository(readCtx);

        var loaded = await readRepo.GetByIdAsync(nationalElection.Id);
        var missing = await readRepo.GetByIdAsync(Guid.NewGuid());
        var all = (await readRepo.GetAllAsync()).ToList();
        var municipal = (await readRepo.GetAllAsync(scope: "municipal", country: "denmark")).ToList();

        Assert.NotNull(loaded);
        Assert.Equal(["Parliament", "Prime Minister"], loaded.Positions);
        Assert.Null(missing);
        Assert.Equal(2, all.Count);
        Assert.Equal("Copenhagen City Council", all[0].Title); // Ordered by StartDate
        Assert.Single(municipal);
        Assert.Equal("Copenhagen City Council", municipal[0].Title);
        Assert.Empty(readCtx.ChangeTracker.Entries());
    }
}

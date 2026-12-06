using Backend.Core.Models;
using Backend.Infrastructure.Database.Repositories;

namespace Backend.Tests.Repositories;

public class AuditRepositoryTests
{
    [Fact]
    public async Task AddAndGetRecentAsync_OrdersDescending_FiltersByActorAndEntity_AndUsesNoTracking()
    {
        // Arrange
        using var db = new SqliteTestDatabase();
        var actorA = Guid.NewGuid();
        var actorB = Guid.NewGuid();

        using (var writeCtx = db.CreateContext())
        {
            var repo = new AuditRepository(writeCtx);
            await repo.AddAsync(new AuditLog
            {
                Id = Guid.NewGuid(),
                ActorUserId = actorA,
                Action = "Candidate.Created",
                EntityType = "CandidateProfile",
                Outcome = "Success",
                TimestampUtc = DateTime.UtcNow.AddMinutes(-10)
            });
            await repo.AddAsync(new AuditLog
            {
                Id = Guid.NewGuid(),
                ActorUserId = actorA,
                Action = "Promise.Created",
                EntityType = "CandidatePromise",
                Outcome = "Success",
                TimestampUtc = DateTime.UtcNow.AddMinutes(-1)
            });
            await repo.AddAsync(new AuditLog
            {
                Id = Guid.NewGuid(),
                ActorUserId = actorB,
                Action = "Election.Created",
                EntityType = "Election",
                Outcome = "Success",
                TimestampUtc = DateTime.UtcNow
            });
        }

        // Act & Assert
        using var readCtx = db.CreateContext();
        var readRepo = new AuditRepository(readCtx);

        var actorALogs = await readRepo.GetRecentAsync(limit: 10, actorUserId: actorA);
        Assert.Equal(2, actorALogs.Count);
        Assert.Equal("Promise.Created", actorALogs[0].Action);
        Assert.Equal("Candidate.Created", actorALogs[1].Action);

        var promiseLogs = await readRepo.GetRecentAsync(limit: 10, actorUserId: actorA, entityType: "CandidatePromise");
        Assert.Single(promiseLogs);
        Assert.Empty(readCtx.ChangeTracker.Entries());
    }
}

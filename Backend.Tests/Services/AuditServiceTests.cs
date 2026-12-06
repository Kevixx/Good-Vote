using Backend.Core.Interfaces;
using Backend.Core.Models;
using Backend.Core.Services;
using Microsoft.Extensions.Logging;
using Moq;

namespace Backend.Tests.Services;

public class AuditServiceTests
{
    private readonly Mock<IAuditRepository> _repoMock = new();
    private readonly Mock<ILogger<AuditService>> _loggerMock = new();

    [Fact]
    public async Task RecordAsync_PersistsUtcAuditLog_AndRedactsSecretsAndControlChars()
    {
        // Arrange
        var service = new AuditService(_repoMock.Object, _loggerMock.Object);
        var actorId = Guid.NewGuid();
        AuditLog? captured = null;
        _repoMock.Setup(r => r.AddAsync(It.IsAny<AuditLog>()))
            .Callback<AuditLog>(entry => captured = entry)
            .Returns(Task.CompletedTask);

        var unsafeDetails =
            "Attempted login\r\nwith Bearer super.secret.token password=mySecret123 " +
            "and eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxMjMifQ.signature123";

        // Act
        await service.RecordAsync(
            action: "Candidate.Updated\n",
            entityType: "CandidateProfile",
            entityId: "cand-1",
            actorUserId: actorId,
            outcome: "Success",
            details: unsafeDetails,
            correlationId: "corr-123\r\nINJECTED!");

        // Assert
        Assert.NotNull(captured);
        Assert.Equal(DateTimeKind.Utc, captured!.TimestampUtc.Kind);
        Assert.Equal("Candidate.Updated", captured.Action);
        Assert.Equal("CandidateProfile", captured.EntityType);
        Assert.Equal("cand-1", captured.EntityId);
        Assert.Equal(actorId, captured.ActorUserId);
        Assert.Equal("corr-123INJECTED", captured.CorrelationId);
        Assert.DoesNotContain("\n", captured.Details!);
        Assert.DoesNotContain("\r", captured.Details!);
        Assert.DoesNotContain("super.secret.token", captured.Details!);
        Assert.DoesNotContain("mySecret123", captured.Details!);
        Assert.DoesNotContain("eyJhbGciOiJIUzI1NiJ9", captured.Details!);
        Assert.Contains("[REDACTED]", captured.Details!);
        Assert.Contains("[REDACTED_JWT]", captured.Details!);
    }

    [Fact]
    public void SanitizeDetails_TruncatesOverlongStrings_AndHandlesNull()
    {
        // Arrange
        var longText = new string('x', 1500);

        // Act & Assert
        Assert.Null(AuditService.SanitizeDetails(null));
        Assert.Null(AuditService.SanitizeDetails("   "));
        Assert.Equal(1000, AuditService.SanitizeDetails(longText)!.Length);
    }

    [Fact]
    public void SanitizeCorrelationId_ClampsLength_AndRejectsEmptyOrSymbolOnlyValues()
    {
        // Arrange
        var longId = new string('a', 100);

        // Act & Assert
        Assert.Null(AuditService.SanitizeCorrelationId(null));
        Assert.Null(AuditService.SanitizeCorrelationId("   \r\n!!!   "));
        Assert.Equal(64, AuditService.SanitizeCorrelationId(longId)!.Length);
    }

    [Fact]
    public async Task GetMyAuditTrailAsync_ClampsLimitAndMapsDtos()
    {
        // Arrange
        var service = new AuditService(_repoMock.Object, _loggerMock.Object);
        var actorId = Guid.NewGuid();
        var logId = Guid.NewGuid();
        _repoMock.Setup(r => r.GetRecentAsync(200, actorId, null))
            .ReturnsAsync([
                new AuditLog
                {
                    Id = logId,
                    ActorUserId = actorId,
                    Action = "Promise.Created",
                    EntityType = "CandidatePromise",
                    EntityId = "p-1",
                    Outcome = "Success",
                    CorrelationId = "req-1",
                    Details = "Published promise",
                    TimestampUtc = DateTime.UtcNow
                }
            ]);

        // Act
        var result = await service.GetMyAuditTrailAsync(actorId, limit: 999);

        // Assert
        Assert.Single(result);
        Assert.Equal(logId, result[0].Id);
        Assert.Equal("Promise.Created", result[0].Action);
        _repoMock.Verify(r => r.GetRecentAsync(200, actorId, null), Times.Once);
    }

    [Fact]
    public async Task DomainServices_EmitAuditEntries_WhenAuditServiceIsInjected()
    {
        // Arrange
        var auditMock = new Mock<IAuditService>();
        var userId = Guid.NewGuid();
        var candId = Guid.NewGuid();

        var candRepo = new Mock<ICandidateRepository>();
        candRepo.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync((CandidateProfile?)null);
        candRepo.Setup(r => r.AddAsync(It.IsAny<CandidateProfile>()))
            .ReturnsAsync((CandidateProfile p) => { p.Id = candId; return p; });
        candRepo.Setup(r => r.GetTrackedByUserIdAsync(userId))
            .ReturnsAsync(new CandidateProfile { Id = candId, UserId = userId, FirstName = "Ada", LastName = "L", Agenda = "Energy" });
        candRepo.Setup(r => r.UpdateAsync(It.IsAny<CandidateProfile>()))
            .ReturnsAsync((CandidateProfile p) => p);

        var candService = new CandidateService(candRepo.Object, auditMock.Object);
        await candService.CreateProfileAsync(userId, new CreateCandidateDto
        {
            FirstName = "Ada",
            LastName = "Lovelace",
            Agenda = "Clean public transit and transparent spending"
        });
        await candService.UpdateProfileAsync(userId, new CandidateDto
        {
            Id = candId,
            FirstName = "Ada",
            LastName = "Lovelace",
            Agenda = "Clean public transit and transparent spending"
        });

        candRepo.Setup(r => r.GetByUserIdAsync(userId))
            .ReturnsAsync(new CandidateProfile { Id = candId, UserId = userId, FirstName = "Ada", LastName = "L", Agenda = "Energy" });
        await candService.DeleteProfileAsync(userId);

        var partyRepo = new Mock<IPartyRepository>();
        partyRepo.Setup(r => r.AddAsync(It.IsAny<PoliticalParty>())).ReturnsAsync((PoliticalParty p) => p);
        var partyService = new PartyService(candRepo.Object, partyRepo.Object, auditMock.Object);
        await partyService.CreatePartyAsync(userId, new Backend.Core.DTOs.CreatePartyDto
        {
            Name = "Civic Integrity Party",
            Description = "Focused on transparent budgets and green transit."
        });

        var electionRepo = new Mock<IElectionRepository>();
        electionRepo.Setup(r => r.AddAsync(It.IsAny<Election>())).ReturnsAsync((Election e) => e);
        var electionService = new ElectionService(electionRepo.Object, auditMock.Object);
        await electionService.CreateElectionAsync(userId, new Backend.Core.DTOs.CreateElectionDto
        {
            Title = "Municipal Vote 2027",
            Description = "Local council election for city districts.",
            Scope = "Municipal",
            StartDate = DateTime.UtcNow.AddDays(5),
            EndDate = DateTime.UtcNow.AddDays(10)
        });

        // Assert
        auditMock.Verify(a => a.RecordAsync("Candidate.Created", nameof(CandidateProfile), It.IsAny<string?>(), userId, "Success", It.IsAny<string?>(), null), Times.Once);
        auditMock.Verify(a => a.RecordAsync("Candidate.Updated", nameof(CandidateProfile), It.IsAny<string?>(), userId, "Success", It.IsAny<string?>(), null), Times.Once);
        auditMock.Verify(a => a.RecordAsync("Candidate.Deleted", nameof(CandidateProfile), It.IsAny<string?>(), userId, "Success", It.IsAny<string?>(), null), Times.Once);
        auditMock.Verify(a => a.RecordAsync("Party.Created", nameof(PoliticalParty), It.IsAny<string?>(), userId, "Success", It.IsAny<string?>(), null), Times.Once);
        auditMock.Verify(a => a.RecordAsync("Election.Created", nameof(Election), It.IsAny<string?>(), userId, "Success", It.IsAny<string?>(), null), Times.Once);
    }
}

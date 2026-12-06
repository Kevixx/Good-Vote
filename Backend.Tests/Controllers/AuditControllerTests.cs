using Backend.Controllers;
using Backend.Core.DTOs;
using Backend.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Backend.Tests.Controllers;

public class AuditControllerTests
{
    private readonly Mock<IAuditService> _serviceMock = new();

    [Fact]
    public async Task GetMyAuditTrail_WhenNoValidUserClaim_ReturnsUnauthorized()
    {
        // Arrange
        var controller = new AuditController(_serviceMock.Object);
        ControllerTestHelper.AttachInvalidUserId(controller, "not-a-guid");

        // Act
        var result = await controller.GetMyAuditTrail();

        // Assert
        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public async Task GetMyAuditTrail_WhenAuthenticated_ReturnsOkWithUserLogs()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var expected = new List<AuditLogDto>
        {
            new() { Id = Guid.NewGuid(), ActorUserId = userId, Action = "Candidate.Created", EntityType = "CandidateProfile" }
        };
        _serviceMock.Setup(s => s.GetMyAuditTrailAsync(userId, 25)).ReturnsAsync(expected);

        var controller = new AuditController(_serviceMock.Object);
        ControllerTestHelper.AttachUser(controller, userId);

        // Act
        var result = await controller.GetMyAuditTrail(25);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result);
        var logs = Assert.IsType<List<AuditLogDto>>(ok.Value);
        Assert.Single(logs);
        Assert.Equal("Candidate.Created", logs[0].Action);
    }
}

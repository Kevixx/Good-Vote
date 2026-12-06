using Backend.Controllers;
using Backend.Core.DTOs;
using Backend.Core.Models;
using Backend.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Backend.Tests.Controllers;

public class ElectionControllerTests
{
    private readonly Mock<IElectionService> _serviceMock;
    private readonly ElectionController _sut;

    public ElectionControllerTests()
    {
        _serviceMock = new Mock<IElectionService>();
        _sut = new ElectionController(_serviceMock.Object);
    }

    [Fact]
    public async Task CreateElection_WithValidDto_ReturnsCreatedAtAction()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var dto = new CreateElectionDto
        {
            Title = "General Election",
            Description = "National vote",
            StartDate = DateTime.UtcNow.AddDays(10),
            EndDate = DateTime.UtcNow.AddDays(12)
        };
        var createdElection = new Election { Id = Guid.NewGuid(), Title = dto.Title };

        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock.Setup(s => s.CreateElectionAsync(userId, dto)).ReturnsAsync(createdElection);

        // Act
        var result = await _sut.CreateElection(dto);

        // Assert
        var created = Assert.IsType<CreatedAtActionResult>(result);
        Assert.Equal(nameof(ElectionController.GetElection), created.ActionName);
        Assert.Same(createdElection, created.Value);
    }

    [Fact]
    public async Task CreateElection_WhenDatesInvalid_ReturnsBadRequest()
    {
        // Arrange
        var userId = Guid.NewGuid();
        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock
            .Setup(s => s.CreateElectionAsync(userId, It.IsAny<CreateElectionDto>()))
            .ThrowsAsync(new ArgumentException("End date must be after start date."));

        // Act
        var result = await _sut.CreateElection(new CreateElectionDto());

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task CreateElection_WithInvalidToken_ReturnsUnauthorized()
    {
        ControllerTestHelper.AttachUser(_sut, null);
        Assert.IsType<UnauthorizedObjectResult>(await _sut.CreateElection(new CreateElectionDto()));
    }

    [Fact]
    public async Task GetElection_WhenFound_ReturnsOk_AndWhenMissing_ReturnsNotFound()
    {
        // Arrange
        var election = new Election { Id = Guid.NewGuid(), Title = "Local Election" };
        var missingId = Guid.NewGuid();
        _serviceMock.Setup(s => s.GetElectionByIdAsync(election.Id)).ReturnsAsync(election);
        _serviceMock.Setup(s => s.GetElectionByIdAsync(missingId)).ReturnsAsync((Election?)null);

        // Act & Assert
        var ok = Assert.IsType<OkObjectResult>(await _sut.GetElection(election.Id));
        Assert.Same(election, ok.Value);
        Assert.IsType<NotFoundObjectResult>(await _sut.GetElection(missingId));
    }
}

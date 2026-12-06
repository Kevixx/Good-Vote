using Backend.Controllers;
using Backend.Core.DTOs;
using Backend.Core.Models;
using Backend.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Backend.Tests.Controllers;

public class PartyControllerTests
{
    private readonly Mock<IPartyService> _serviceMock;
    private readonly PartyController _sut;

    public PartyControllerTests()
    {
        _serviceMock = new Mock<IPartyService>();
        _sut = new PartyController(_serviceMock.Object);
    }

    [Fact]
    public async Task CreateParty_WhenAuthorizedCandidate_ReturnsCreatedAtAction()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var dto = new CreatePartyDto { Name = "Civic Party", Description = "Open civic governance" };
        var createdParty = new PoliticalParty { Id = Guid.NewGuid(), Name = dto.Name, Description = dto.Description };

        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock.Setup(s => s.CreatePartyAsync(userId, dto)).ReturnsAsync(createdParty);

        // Act
        var result = await _sut.CreateParty(dto);

        // Assert
        var created = Assert.IsType<CreatedAtActionResult>(result);
        Assert.Same(createdParty, created.Value);
    }

    [Fact]
    public async Task CreateParty_WhenNotCandidate_Returns403Forbidden()
    {
        // Arrange
        var userId = Guid.NewGuid();
        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock
            .Setup(s => s.CreatePartyAsync(userId, It.IsAny<CreatePartyDto>()))
            .ThrowsAsync(new UnauthorizedAccessException("Candidate profile required."));

        // Act
        var result = await _sut.CreateParty(new CreatePartyDto());

        // Assert
        var statusResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, statusResult.StatusCode);
    }

    [Fact]
    public async Task CreateParty_WithInvalidToken_ReturnsUnauthorized()
    {
        ControllerTestHelper.AttachInvalidUserId(_sut, "invalid-guid");
        Assert.IsType<UnauthorizedObjectResult>(await _sut.CreateParty(new CreatePartyDto()));
    }

    [Fact]
    public async Task GetParty_WhenFound_ReturnsOk_AndWhenMissing_ReturnsNotFound()
    {
        // Arrange
        var party = new PoliticalParty { Id = Guid.NewGuid(), Name = "Civic Party" };
        var missingId = Guid.NewGuid();
        _serviceMock.Setup(s => s.GetPartyByIdAsync(party.Id)).ReturnsAsync(party);
        _serviceMock.Setup(s => s.GetPartyByIdAsync(missingId)).ReturnsAsync((PoliticalParty?)null);

        // Act & Assert
        var ok = Assert.IsType<OkObjectResult>(await _sut.GetParty(party.Id));
        Assert.Same(party, ok.Value);
        Assert.IsType<NotFoundObjectResult>(await _sut.GetParty(missingId));
    }
}

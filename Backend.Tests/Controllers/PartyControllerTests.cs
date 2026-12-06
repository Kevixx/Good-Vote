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
    public async Task GetAllParties_ReturnsOkWithParties()
    {
        var parties = new List<PartyDto> { new() { Id = Guid.NewGuid(), Name = "Civic Party" } };
        _serviceMock.Setup(s => s.GetAllPartiesAsync()).ReturnsAsync(parties);

        var ok = Assert.IsType<OkObjectResult>(await _sut.GetAllParties());
        Assert.Same(parties, ok.Value);
    }

    [Fact]
    public async Task CreateParty_WhenAuthorizedCandidate_ReturnsCreatedAtActionWithPartyDto()
    {
        var userId = Guid.NewGuid();
        var dto = new CreatePartyDto { Name = "Civic Party", Description = "Open civic governance" };
        var createdParty = new PoliticalParty { Id = Guid.NewGuid(), Name = dto.Name, Description = dto.Description };

        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock.Setup(s => s.CreatePartyAsync(userId, dto)).ReturnsAsync(createdParty);

        var result = await _sut.CreateParty(dto);

        var created = Assert.IsType<CreatedAtActionResult>(result);
        var responseDto = Assert.IsType<PartyDto>(created.Value);
        Assert.Equal(createdParty.Id, responseDto.Id);
    }

    [Fact]
    public async Task CreateParty_HandlesForbiddenAndUnauthorized()
    {
        var userId = Guid.NewGuid();
        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock.Setup(s => s.CreatePartyAsync(userId, It.IsAny<CreatePartyDto>()))
            .ThrowsAsync(new UnauthorizedAccessException("Candidate profile required."));

        var statusResult = Assert.IsType<ObjectResult>(await _sut.CreateParty(new CreatePartyDto()));
        Assert.Equal(403, statusResult.StatusCode);

        ControllerTestHelper.AttachInvalidUserId(_sut, "invalid-guid");
        Assert.IsType<UnauthorizedObjectResult>(await _sut.CreateParty(new CreatePartyDto()));
    }

    [Fact]
    public async Task GetParty_WhenFound_ReturnsOk_AndWhenMissing_ReturnsNotFound()
    {
        var party = new PoliticalParty { Id = Guid.NewGuid(), Name = "Civic Party" };
        var missingId = Guid.NewGuid();
        _serviceMock.Setup(s => s.GetPartyByIdAsync(party.Id)).ReturnsAsync(party);
        _serviceMock.Setup(s => s.GetPartyByIdAsync(missingId)).ReturnsAsync((PoliticalParty?)null);

        var ok = Assert.IsType<OkObjectResult>(await _sut.GetParty(party.Id));
        var dto = Assert.IsType<PartyDto>(ok.Value);
        Assert.Equal(party.Id, dto.Id);
        Assert.IsType<NotFoundObjectResult>(await _sut.GetParty(missingId));
    }
}

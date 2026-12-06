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
    public async Task GetAllElections_ReturnsOkWithElectionList()
    {
        var elections = new List<ElectionDto>
        {
            new() { Id = Guid.NewGuid(), Title = "Parliament Vote", Scope = ElectionScopes.National }
        };
        _serviceMock.Setup(s => s.GetAllElectionsAsync(ElectionScopes.National, "Denmark")).ReturnsAsync(elections);

        var result = await _sut.GetAllElections(ElectionScopes.National, "Denmark");

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(elections, ok.Value);
    }

    [Fact]
    public async Task CreateElection_WithValidDto_ReturnsCreatedAtActionWithElectionDto()
    {
        var userId = Guid.NewGuid();
        var dto = new CreateElectionDto
        {
            Title = "General Election",
            Description = "National vote",
            Scope = ElectionScopes.National,
            Positions = ["Parliament"],
            StartDate = DateTime.UtcNow.AddDays(10),
            EndDate = DateTime.UtcNow.AddDays(12)
        };
        var createdElection = new Election { Id = Guid.NewGuid(), Title = dto.Title, Scope = dto.Scope, Positions = dto.Positions };

        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock.Setup(s => s.CreateElectionAsync(userId, dto)).ReturnsAsync(createdElection);

        var result = await _sut.CreateElection(dto);

        var created = Assert.IsType<CreatedAtActionResult>(result);
        Assert.Equal(nameof(ElectionController.GetElection), created.ActionName);
        var responseDto = Assert.IsType<ElectionDto>(created.Value);
        Assert.Equal(createdElection.Id, responseDto.Id);
    }

    [Fact]
    public async Task CreateElection_HandlesArgumentExceptionAndUnauthorized()
    {
        var userId = Guid.NewGuid();
        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock.Setup(s => s.CreateElectionAsync(userId, It.IsAny<CreateElectionDto>()))
            .ThrowsAsync(new ArgumentException("Invalid dates"));

        Assert.IsType<BadRequestObjectResult>(await _sut.CreateElection(new CreateElectionDto()));

        ControllerTestHelper.AttachUser(_sut, null);
        Assert.IsType<UnauthorizedObjectResult>(await _sut.CreateElection(new CreateElectionDto()));
    }

    [Fact]
    public async Task GetElection_WhenFound_ReturnsOk_AndWhenMissing_ReturnsNotFound()
    {
        var election = new Election { Id = Guid.NewGuid(), Title = "Local Election", Scope = ElectionScopes.Municipal };
        var missingId = Guid.NewGuid();
        _serviceMock.Setup(s => s.GetElectionByIdAsync(election.Id)).ReturnsAsync(election);
        _serviceMock.Setup(s => s.GetElectionByIdAsync(missingId)).ReturnsAsync((Election?)null);

        var ok = Assert.IsType<OkObjectResult>(await _sut.GetElection(election.Id));
        var dto = Assert.IsType<ElectionDto>(ok.Value);
        Assert.Equal(election.Id, dto.Id);
        Assert.IsType<NotFoundObjectResult>(await _sut.GetElection(missingId));
    }
}

using Backend.Controllers;
using Backend.Core.DTOs;
using Backend.Core.Interfaces;
using Backend.Core.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Backend.Tests.Controllers;

public class CandidateControllerTests
{
    private readonly Mock<ICandidateService> _serviceMock;
    private readonly CandidateController _sut;

    public CandidateControllerTests()
    {
        _serviceMock = new Mock<ICandidateService>();
        _sut = new CandidateController(_serviceMock.Object);
    }

    [Fact]
    public async Task CreateProfile_WithValidToken_ReturnsCreatedAtActionWithMappedDto()
    {
        var userId = Guid.NewGuid();
        var partyId = Guid.NewGuid();
        var profile = new CandidateProfile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FirstName = "Ada",
            LastName = "Lovelace",
            Agenda = "Agenda",
            Beliefs = ["Education"],
            Parties = [new PoliticalParty { Id = partyId, Name = "Science Party" }]
        };
        var dto = new CreateCandidateDto { FirstName = "Ada", LastName = "Lovelace", Agenda = "Agenda" };

        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock.Setup(s => s.CreateProfileAsync(userId, dto)).ReturnsAsync(profile);

        var result = await _sut.CreateProfile(dto);

        var created = Assert.IsType<CreatedAtActionResult>(result);
        Assert.Equal(nameof(CandidateController.GetProfile), created.ActionName);
        var responseDto = Assert.IsType<CandidateDto>(created.Value);
        Assert.Equal([partyId], responseDto.PartyIds);
        Assert.Equal(["Education"], responseDto.Beliefs);
    }

    [Fact]
    public async Task CreateProfile_HandlesInvalidTokenAndConflict()
    {
        ControllerTestHelper.AttachInvalidUserId(_sut, "not-a-guid");
        Assert.IsType<UnauthorizedObjectResult>(await _sut.CreateProfile(new CreateCandidateDto()));

        var userId = Guid.NewGuid();
        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock.Setup(s => s.CreateProfileAsync(userId, It.IsAny<CreateCandidateDto>()))
            .ThrowsAsync(new InvalidOperationException("Already registered."));

        Assert.IsType<ConflictObjectResult>(await _sut.CreateProfile(new CreateCandidateDto()));
    }

    [Fact]
    public async Task GetProfile_ReturnsOkOrNotFound()
    {
        var profile = new CandidateProfile { Id = Guid.NewGuid(), FirstName = "Ada" };
        var missingId = Guid.NewGuid();
        _serviceMock.Setup(s => s.GetProfileByIdAsync(profile.Id)).ReturnsAsync(profile);
        _serviceMock.Setup(s => s.GetProfileByIdAsync(missingId)).ReturnsAsync((CandidateProfile?)null);

        Assert.IsType<OkObjectResult>(await _sut.GetProfile(profile.Id));
        Assert.IsType<NotFoundObjectResult>(await _sut.GetProfile(missingId));
    }

    [Fact]
    public async Task GetMyProfile_HandlesFoundNoContentAndUnauthorized()
    {
        var userId = Guid.NewGuid();
        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock.SetupSequence(s => s.GetProfileByUserIdAsync(userId))
            .ReturnsAsync(new CandidateProfile { Id = Guid.NewGuid(), UserId = userId })
            .ReturnsAsync((CandidateProfile?)null);

        Assert.IsType<OkObjectResult>(await _sut.GetMyProfile());
        Assert.IsType<NoContentResult>(await _sut.GetMyProfile());

        ControllerTestHelper.AttachUser(_sut, null);
        Assert.IsType<UnauthorizedObjectResult>(await _sut.GetMyProfile());
    }

    [Fact]
    public async Task GetAllCandidates_WithoutFiltersPassesNull_AndWithFiltersPassesFilterDto()
    {
        var electionId = Guid.NewGuid();
        var partyId = Guid.NewGuid();
        var list = new List<CandidateDto> { new() { Id = Guid.NewGuid(), FirstName = "Ada" } };

        _serviceMock.Setup(s => s.GetAllCandidatesAsync(null)).ReturnsAsync(list);
        _serviceMock.Setup(s => s.GetAllCandidatesAsync(It.Is<CandidateFilterDto>(f =>
            f != null &&
            f.Query == "ada" &&
            f.ElectionId == electionId &&
            f.Scope == "National" &&
            f.Position == "Parliament" &&
            f.PartyId == partyId &&
            f.Beliefs != null && f.Beliefs.Contains("Climate")))).ReturnsAsync(list);

        var unfiltered = await _sut.GetAllCandidates();
        var filtered = await _sut.GetAllCandidates("ada", ["Climate"], electionId, "National", "Parliament", partyId);

        Assert.IsType<OkObjectResult>(unfiltered);
        Assert.IsType<OkObjectResult>(filtered);
        _serviceMock.Verify(s => s.GetAllCandidatesAsync(null), Times.Once);
        _serviceMock.Verify(s => s.GetAllCandidatesAsync(It.IsNotNull<CandidateFilterDto>()), Times.Once);
    }

    [Fact]
    public async Task GetBeliefPool_ReturnsOkWithCommonBeliefs()
    {
        IReadOnlyList<string> beliefs = ["Climate Action", "Education", "Open Science"];
        _serviceMock.Setup(s => s.GetBeliefPoolAsync()).ReturnsAsync(beliefs);

        var ok = Assert.IsType<OkObjectResult>(await _sut.GetBeliefPool());
        Assert.Same(beliefs, ok.Value);
    }

    [Fact]
    public async Task IsCandidate_UpdateProfile_AndDeleteProfile_HandleAllStatusCodes()
    {
        var userId = Guid.NewGuid();
        var dto = new CandidateDto { Id = Guid.NewGuid(), FirstName = "Updated" };
        ControllerTestHelper.AttachUser(_sut, userId);

        _serviceMock.Setup(s => s.IsCandidateAsync(userId)).ReturnsAsync(true);
        Assert.IsType<OkObjectResult>(await _sut.IsCandidate());

        _serviceMock.Setup(s => s.UpdateProfileAsync(userId, dto)).ReturnsAsync(new CandidateProfile { Id = dto.Id });
        Assert.IsType<OkObjectResult>(await _sut.UpdateProfile(dto));

        _serviceMock.Setup(s => s.UpdateProfileAsync(userId, dto)).ThrowsAsync(new KeyNotFoundException());
        Assert.IsType<NotFoundObjectResult>(await _sut.UpdateProfile(dto));

        _serviceMock.Setup(s => s.DeleteProfileAsync(userId)).Returns(Task.CompletedTask);
        Assert.IsType<OkObjectResult>(await _sut.DeleteProfile());

        _serviceMock.Setup(s => s.DeleteProfileAsync(userId)).ThrowsAsync(new KeyNotFoundException());
        Assert.IsType<NotFoundObjectResult>(await _sut.DeleteProfile());

        ControllerTestHelper.AttachUser(_sut, null);
        Assert.IsType<UnauthorizedObjectResult>(await _sut.IsCandidate());
        Assert.IsType<UnauthorizedObjectResult>(await _sut.UpdateProfile(dto));
        Assert.IsType<UnauthorizedObjectResult>(await _sut.DeleteProfile());
    }
}

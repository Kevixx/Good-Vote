using Backend.Controllers;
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
        // Arrange
        var userId = Guid.NewGuid();
        var partyId = Guid.NewGuid();
        var profile = new CandidateProfile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FirstName = "Ada",
            LastName = "Lovelace",
            Bio = "Bio",
            LinkedInUrl = "https://linkedin.com/in/ada",
            Agenda = "Agenda",
            KeyWords = ["Science"],
            Parties = [new PoliticalParty { Id = partyId }]
        };
        var dto = new CreateCandidateDto { FirstName = "Ada", LastName = "Lovelace", Agenda = "Agenda" };

        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock.Setup(s => s.CreateProfileAsync(userId, dto)).ReturnsAsync(profile);

        // Act
        var result = await _sut.CreateProfile(dto);

        // Assert
        var created = Assert.IsType<CreatedAtActionResult>(result);
        Assert.Equal(nameof(CandidateController.GetProfile), created.ActionName);
        var responseDto = Assert.IsType<CandidateDto>(created.Value);
        Assert.Equal(profile.Id, responseDto.Id);
        Assert.Equal([partyId], responseDto.PartyIds);
    }

    [Fact]
    public async Task CreateProfile_WithMissingOrInvalidClaim_ReturnsUnauthorized()
    {
        // Arrange
        ControllerTestHelper.AttachInvalidUserId(_sut, "not-a-guid");

        // Act
        var result = await _sut.CreateProfile(new CreateCandidateDto());

        // Assert
        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public async Task CreateProfile_WhenDuplicateProfile_ReturnsConflict()
    {
        // Arrange
        var userId = Guid.NewGuid();
        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock
            .Setup(s => s.CreateProfileAsync(userId, It.IsAny<CreateCandidateDto>()))
            .ThrowsAsync(new InvalidOperationException("Already registered."));

        // Act
        var result = await _sut.CreateProfile(new CreateCandidateDto());

        // Assert
        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public async Task GetProfile_WhenFound_ReturnsOkWithDto()
    {
        // Arrange
        var profile = new CandidateProfile { Id = Guid.NewGuid(), FirstName = "Ada", LastName = "Lovelace" };
        _serviceMock.Setup(s => s.GetProfileByIdAsync(profile.Id)).ReturnsAsync(profile);

        // Act
        var result = await _sut.GetProfile(profile.Id);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<CandidateDto>(ok.Value);
        Assert.Equal(profile.Id, dto.Id);
    }

    [Fact]
    public async Task GetProfile_WhenNotFound_ReturnsNotFound()
    {
        // Arrange
        var id = Guid.NewGuid();
        _serviceMock.Setup(s => s.GetProfileByIdAsync(id)).ReturnsAsync((CandidateProfile?)null);

        // Act
        var result = await _sut.GetProfile(id);

        // Assert
        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task GetMyProfile_WhenFound_ReturnsOk_AndWhenMissing_ReturnsNoContent()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var profile = new CandidateProfile { Id = Guid.NewGuid(), UserId = userId, FirstName = "Ada" };
        ControllerTestHelper.AttachUser(_sut, userId);

        _serviceMock.SetupSequence(s => s.GetProfileByUserIdAsync(userId))
            .ReturnsAsync(profile)
            .ReturnsAsync((CandidateProfile?)null);

        // Act
        var foundResult = await _sut.GetMyProfile();
        var emptyResult = await _sut.GetMyProfile();

        // Assert
        Assert.IsType<OkObjectResult>(foundResult);
        Assert.IsType<NoContentResult>(emptyResult);
    }

    [Fact]
    public async Task GetMyProfile_WithMissingClaim_ReturnsUnauthorized()
    {
        ControllerTestHelper.AttachUser(_sut, null);
        Assert.IsType<UnauthorizedObjectResult>(await _sut.GetMyProfile());
    }

    [Fact]
    public async Task GetAllCandidates_ReturnsOkWithCandidateDtos()
    {
        // Arrange
        var list = new List<CandidateDto> { new() { Id = Guid.NewGuid(), FirstName = "Ada" } };
        _serviceMock.Setup(s => s.GetAllCandidatesAsync()).ReturnsAsync(list);

        // Act
        var result = await _sut.GetAllCandidates();

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(list, ok.Value);
    }

    [Fact]
    public async Task IsCandidate_WithValidToken_ReturnsOk_AndWithInvalidToken_ReturnsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock.Setup(s => s.IsCandidateAsync(userId)).ReturnsAsync(true);

        // Act
        var okResult = await _sut.IsCandidate();

        ControllerTestHelper.AttachUser(_sut, null);
        var unauthorizedResult = await _sut.IsCandidate();

        // Assert
        Assert.IsType<OkObjectResult>(okResult);
        Assert.IsType<UnauthorizedObjectResult>(unauthorizedResult);
    }

    [Fact]
    public async Task UpdateProfile_HandlesSuccessNotFoundAndUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var dto = new CandidateDto { Id = Guid.NewGuid(), FirstName = "Updated" };
        var updatedProfile = new CandidateProfile { Id = dto.Id, UserId = userId, FirstName = "Updated" };

        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock.Setup(s => s.UpdateProfileAsync(userId, dto)).ReturnsAsync(updatedProfile);
        var okResult = await _sut.UpdateProfile(dto);

        _serviceMock.Setup(s => s.UpdateProfileAsync(userId, dto)).ThrowsAsync(new KeyNotFoundException());
        var notFoundResult = await _sut.UpdateProfile(dto);

        ControllerTestHelper.AttachUser(_sut, null);
        var unauthorizedResult = await _sut.UpdateProfile(dto);

        // Assert
        Assert.IsType<OkObjectResult>(okResult);
        Assert.IsType<NotFoundObjectResult>(notFoundResult);
        Assert.IsType<UnauthorizedObjectResult>(unauthorizedResult);
    }

    [Fact]
    public async Task DeleteProfile_HandlesSuccessNotFoundAndUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        ControllerTestHelper.AttachUser(_sut, userId);

        _serviceMock.Setup(s => s.DeleteProfileAsync(userId)).Returns(Task.CompletedTask);
        var okResult = await _sut.DeleteProfile();

        _serviceMock.Setup(s => s.DeleteProfileAsync(userId)).ThrowsAsync(new KeyNotFoundException());
        var notFoundResult = await _sut.DeleteProfile();

        ControllerTestHelper.AttachUser(_sut, null);
        var unauthorizedResult = await _sut.DeleteProfile();

        // Assert
        Assert.IsType<OkObjectResult>(okResult);
        Assert.IsType<NotFoundObjectResult>(notFoundResult);
        Assert.IsType<UnauthorizedObjectResult>(unauthorizedResult);
    }
}

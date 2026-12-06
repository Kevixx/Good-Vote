using Backend.Core.Interfaces;
using Backend.Core.Models;
using Backend.Core.Services;
using Moq;

namespace Backend.Tests.Services;

public class CandidateServiceTests
{
    private readonly Mock<ICandidateRepository> _repositoryMock;
    private readonly CandidateService _sut;

    public CandidateServiceTests()
    {
        _repositoryMock = new Mock<ICandidateRepository>();
        _sut = new CandidateService(_repositoryMock.Object);
    }

    [Fact]
    public async Task CreateProfileAsync_WhenUserHasNoProfile_CreatesProfileWithPartiesAndUtcTimestamp()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var partyId1 = Guid.NewGuid();
        var partyId2 = Guid.NewGuid();
        var dto = new CreateCandidateDto
        {
            FirstName = "Ada",
            LastName = "Lovelace",
            Bio = "Mathematician and open-policy advocate.",
            LinkedInUrl = "https://linkedin.com/in/adalovelace",
            Agenda = "Open science and public transparency.",
            KeyWords = ["Science", "Transparency"],
            PartyIds = [partyId1, partyId2]
        };

        _repositoryMock
            .Setup(r => r.GetByUserIdAsync(userId))
            .ReturnsAsync((CandidateProfile?)null);

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<CandidateProfile>()))
            .ReturnsAsync((CandidateProfile p) => p);

        // Act
        var result = await _sut.CreateProfileAsync(userId, dto);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(userId, result.UserId);
        Assert.Equal(dto.FirstName, result.FirstName);
        Assert.Equal(dto.LastName, result.LastName);
        Assert.Equal(dto.Bio, result.Bio);
        Assert.Equal(dto.LinkedInUrl, result.LinkedInUrl);
        Assert.Equal(dto.Agenda, result.Agenda);
        Assert.Equal(dto.KeyWords, result.KeyWords);
        Assert.Equal(DateTimeKind.Utc, result.CreatedAt.Kind);
        Assert.Equal([partyId1, partyId2], result.Parties.Select(p => p.Id));

        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<CandidateProfile>()), Times.Once);
    }

    [Fact]
    public async Task CreateProfileAsync_WhenUserAlreadyHasProfile_ThrowsInvalidOperationException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repositoryMock
            .Setup(r => r.GetByUserIdAsync(userId))
            .ReturnsAsync(new CandidateProfile { Id = Guid.NewGuid(), UserId = userId });

        var dto = new CreateCandidateDto { FirstName = "Ada", LastName = "Lovelace", Agenda = "Policy" };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateProfileAsync(userId, dto));
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<CandidateProfile>()), Times.Never);
    }

    [Fact]
    public async Task UpdateProfileAsync_WhenProfileExists_UpdatesFieldsAndReplacesParties()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var oldPartyId = Guid.NewGuid();
        var newPartyId = Guid.NewGuid();
        var existing = new CandidateProfile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FirstName = "Old",
            LastName = "Name",
            Bio = "Old bio",
            Agenda = "Old agenda",
            Parties = [new PoliticalParty { Id = oldPartyId }]
        };

        var dto = new CandidateDto
        {
            Id = existing.Id,
            FirstName = "New",
            LastName = "Name",
            Bio = "Updated bio",
            LinkedInUrl = "https://linkedin.com/in/newname",
            Agenda = "Updated agenda",
            KeyWords = ["Reform"],
            PartyIds = [newPartyId]
        };

        _repositoryMock
            .Setup(r => r.GetTrackedByUserIdAsync(userId))
            .ReturnsAsync(existing);

        _repositoryMock
            .Setup(r => r.UpdateAsync(existing))
            .ReturnsAsync(existing);

        // Act
        var updated = await _sut.UpdateProfileAsync(userId, dto);

        // Assert
        Assert.Equal("New", updated.FirstName);
        Assert.Equal("Updated bio", updated.Bio);
        Assert.Equal("https://linkedin.com/in/newname", updated.LinkedInUrl);
        Assert.Equal("Updated agenda", updated.Agenda);
        Assert.Equal(["Reform"], updated.KeyWords);
        Assert.Single(updated.Parties);
        Assert.Equal(newPartyId, updated.Parties[0].Id);
        _repositoryMock.Verify(r => r.UpdateAsync(existing), Times.Once);
    }

    [Fact]
    public async Task UpdateProfileAsync_WhenProfileDoesNotExist_ThrowsKeyNotFoundException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repositoryMock
            .Setup(r => r.GetTrackedByUserIdAsync(userId))
            .ReturnsAsync((CandidateProfile?)null);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _sut.UpdateProfileAsync(userId, new CandidateDto()));
        _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<CandidateProfile>()), Times.Never);
    }

    [Fact]
    public async Task DeleteProfileAsync_WhenProfileExists_DeletesProfile()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var existing = new CandidateProfile { Id = Guid.NewGuid(), UserId = userId };
        _repositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(existing);

        // Act
        await _sut.DeleteProfileAsync(userId);

        // Assert
        _repositoryMock.Verify(r => r.DeleteAsync(existing), Times.Once);
    }

    [Fact]
    public async Task DeleteProfileAsync_WhenProfileDoesNotExist_ThrowsKeyNotFoundException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync((CandidateProfile?)null);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.DeleteProfileAsync(userId));
        _repositoryMock.Verify(r => r.DeleteAsync(It.IsAny<CandidateProfile>()), Times.Never);
    }

    [Fact]
    public async Task GetProfileByIdAsync_ReturnsProfileFromRepository()
    {
        // Arrange
        var id = Guid.NewGuid();
        var profile = new CandidateProfile { Id = id, FirstName = "Ada" };
        _repositoryMock.Setup(r => r.GetProfileByIdAsync(id)).ReturnsAsync(profile);

        // Act
        var result = await _sut.GetProfileByIdAsync(id);

        // Assert
        Assert.Same(profile, result);
    }

    [Fact]
    public async Task GetProfileByUserIdAsync_ReturnsProfileFromRepository()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var profile = new CandidateProfile { Id = Guid.NewGuid(), UserId = userId };
        _repositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(profile);

        // Act
        var result = await _sut.GetProfileByUserIdAsync(userId);

        // Assert
        Assert.Same(profile, result);
    }

    [Fact]
    public async Task GetAllCandidatesAsync_MapsProfilesAndPartyIdsToDtos()
    {
        // Arrange
        var partyId = Guid.NewGuid();
        var profileId = Guid.NewGuid();
        _repositoryMock
            .Setup(r => r.GetAllAsync())
            .ReturnsAsync([
                new CandidateProfile
                {
                    Id = profileId,
                    FirstName = "Ada",
                    LastName = "Lovelace",
                    Bio = "Bio",
                    LinkedInUrl = "https://linkedin.com/in/ada",
                    Agenda = "Agenda",
                    KeyWords = ["Tech"],
                    Parties = [new PoliticalParty { Id = partyId, Name = "Science Party" }]
                }
            ]);

        // Act
        var results = (await _sut.GetAllCandidatesAsync()).ToList();

        // Assert
        Assert.Single(results);
        Assert.Equal(profileId, results[0].Id);
        Assert.Equal("Ada", results[0].FirstName);
        Assert.Equal([partyId], results[0].PartyIds);
    }

    [Fact]
    public async Task IsCandidateAsync_ReturnsTrueWhenCandidateIdExists_AndFalseWhenNull()
    {
        // Arrange
        var candidateUser = Guid.NewGuid();
        var regularUser = Guid.NewGuid();
        _repositoryMock.Setup(r => r.GetCandidateIdByUserIdAsync(candidateUser)).ReturnsAsync(Guid.NewGuid());
        _repositoryMock.Setup(r => r.GetCandidateIdByUserIdAsync(regularUser)).ReturnsAsync((Guid?)null);

        // Act & Assert
        Assert.True(await _sut.IsCandidateAsync(candidateUser));
        Assert.False(await _sut.IsCandidateAsync(regularUser));
    }
}

using Backend.Core.DTOs;
using Backend.Core.Interfaces;
using Backend.Core.Models;
using Backend.Core.Services;
using Moq;

namespace Backend.Tests.Services;

public class PartyServiceTests
{
    private readonly Mock<ICandidateRepository> _candidateRepoMock;
    private readonly Mock<IPartyRepository> _partyRepoMock;
    private readonly PartyService _sut;

    public PartyServiceTests()
    {
        _candidateRepoMock = new Mock<ICandidateRepository>();
        _partyRepoMock = new Mock<IPartyRepository>();
        _sut = new PartyService(_candidateRepoMock.Object, _partyRepoMock.Object);
    }

    [Fact]
    public async Task CreatePartyAsync_WhenUserIsRegisteredCandidate_CreatesPartyAndJoinsFounder()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var candidate = new CandidateProfile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FirstName = "Ada",
            LastName = "Lovelace"
        };
        var dto = new CreatePartyDto
        {
            Name = "Civic Transparency Party",
            Description = "Focused on accountable and transparent governance."
        };

        _candidateRepoMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(candidate);
        _partyRepoMock
            .Setup(r => r.AddAsync(It.IsAny<PoliticalParty>()))
            .ReturnsAsync((PoliticalParty p) => p);
        _candidateRepoMock
            .Setup(r => r.UpdateAsync(candidate))
            .ReturnsAsync(candidate);

        // Act
        var result = await _sut.CreatePartyAsync(userId, dto);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(dto.Name, result.Name);
        Assert.Equal(dto.Description, result.Description);
        Assert.Equal(candidate.Id, result.FounderCandidateId);
        Assert.Equal(DateTimeKind.Utc, result.CreatedAt.Kind);
        Assert.Contains(result, candidate.Parties);

        _partyRepoMock.Verify(r => r.AddAsync(It.IsAny<PoliticalParty>()), Times.Once);
        _candidateRepoMock.Verify(r => r.UpdateAsync(candidate), Times.Once);
    }

    [Fact]
    public async Task CreatePartyAsync_WhenUserHasNoCandidateProfile_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _candidateRepoMock
            .Setup(r => r.GetByUserIdAsync(userId))
            .ReturnsAsync((CandidateProfile?)null);

        var dto = new CreatePartyDto { Name = "Party", Description = "Description long enough" };

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _sut.CreatePartyAsync(userId, dto));
        _partyRepoMock.Verify(r => r.AddAsync(It.IsAny<PoliticalParty>()), Times.Never);
        _candidateRepoMock.Verify(r => r.UpdateAsync(It.IsAny<CandidateProfile>()), Times.Never);
    }

    [Fact]
    public async Task GetPartyByIdAsync_ReturnsPartyWhenFound_AndNullWhenMissing()
    {
        // Arrange
        var existingId = Guid.NewGuid();
        var missingId = Guid.NewGuid();
        var party = new PoliticalParty { Id = existingId, Name = "Open Future" };

        _partyRepoMock.Setup(r => r.GetByIdAsync(existingId)).ReturnsAsync(party);
        _partyRepoMock.Setup(r => r.GetByIdAsync(missingId)).ReturnsAsync((PoliticalParty?)null);

        // Act & Assert
        Assert.Same(party, await _sut.GetPartyByIdAsync(existingId));
        Assert.Null(await _sut.GetPartyByIdAsync(missingId));
    }
}

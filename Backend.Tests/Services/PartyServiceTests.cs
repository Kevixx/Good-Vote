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
        var userId = Guid.NewGuid();
        var candidate = new CandidateProfile { Id = Guid.NewGuid(), UserId = userId, FirstName = "Ada", LastName = "Lovelace" };
        var dto = new CreatePartyDto { Name = "Civic Transparency Party", Description = "Accountable governance." };

        _candidateRepoMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(candidate);
        _partyRepoMock.Setup(r => r.AddAsync(It.IsAny<PoliticalParty>())).ReturnsAsync((PoliticalParty p) => p);
        _candidateRepoMock.Setup(r => r.UpdateAsync(candidate)).ReturnsAsync(candidate);

        var result = await _sut.CreatePartyAsync(userId, dto);

        Assert.Equal(dto.Name, result.Name);
        Assert.Equal(candidate.Id, result.FounderCandidateId);
        Assert.Contains(result, candidate.Parties);
    }

    [Fact]
    public async Task CreatePartyAsync_WhenUserHasNoCandidateProfile_ThrowsUnauthorizedAccessException()
    {
        var userId = Guid.NewGuid();
        _candidateRepoMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync((CandidateProfile?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _sut.CreatePartyAsync(userId, new CreatePartyDto { Name = "Party", Description = "Description long enough" }));
    }

    [Fact]
    public async Task GetPartyByIdAsync_AndGetAllPartiesAsync_ReturnExpectedResults()
    {
        var party = new PoliticalParty { Id = Guid.NewGuid(), Name = "Open Future", Description = "Open politics" };
        _partyRepoMock.Setup(r => r.GetByIdAsync(party.Id)).ReturnsAsync(party);
        _partyRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync([party]);

        Assert.Same(party, await _sut.GetPartyByIdAsync(party.Id));
        var all = (await _sut.GetAllPartiesAsync()).ToList();
        Assert.Single(all);
        Assert.Equal("Open Future", all[0].Name);
    }
}

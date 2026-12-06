using Backend.Core.DTOs;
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
    public async Task CreateProfileAsync_WhenUserHasNoProfile_CreatesProfileWithBeliefsPartiesAndElections()
    {
        var userId = Guid.NewGuid();
        var partyId = Guid.NewGuid();
        var electionId = Guid.NewGuid();
        var dto = new CreateCandidateDto
        {
            FirstName = "Ada",
            LastName = "Lovelace",
            Bio = "Mathematician and open-policy advocate.",
            LinkedInUrl = "https://linkedin.com/in/adalovelace",
            Agenda = "Open science and public transparency.",
            KeyWords = ["Science", "  Science ", "Transparency"],
            Beliefs = ["Climate Action", "Education", "education"],
            PartyIds = [partyId, partyId],
            Elections =
            [
                new RegisterCandidateElectionDto { ElectionId = electionId, Position = "Parliament" },
                new RegisterCandidateElectionDto { ElectionId = electionId, Position = "parliament" }
            ]
        };

        _repositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync((CandidateProfile?)null);
        _repositoryMock.Setup(r => r.AddAsync(It.IsAny<CandidateProfile>())).ReturnsAsync((CandidateProfile p) => p);

        var result = await _sut.CreateProfileAsync(userId, dto);

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(userId, result.UserId);
        Assert.Equal(["Science", "Transparency"], result.KeyWords);
        Assert.Equal(["Climate Action", "Education"], result.Beliefs);
        Assert.Single(result.Parties);
        Assert.Equal(partyId, result.Parties[0].Id);
        Assert.Single(result.ElectionRegistrations);
        Assert.Equal("Parliament", result.ElectionRegistrations[0].Position);
        Assert.Equal(DateTimeKind.Utc, result.CreatedAt.Kind);
    }

    [Fact]
    public async Task CreateProfileAsync_WhenUserAlreadyHasProfile_ThrowsInvalidOperationException()
    {
        var userId = Guid.NewGuid();
        _repositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(new CandidateProfile { Id = Guid.NewGuid(), UserId = userId });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.CreateProfileAsync(userId, new CreateCandidateDto { FirstName = "Ada", LastName = "Lovelace", Agenda = "Policy" }));
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<CandidateProfile>()), Times.Never);
    }

    [Fact]
    public async Task UpdateProfileAsync_WhenProfileExists_UpdatesFieldsBeliefsPartiesAndElections()
    {
        var userId = Guid.NewGuid();
        var oldPartyId = Guid.NewGuid();
        var newPartyId = Guid.NewGuid();
        var electionId = Guid.NewGuid();
        var existing = new CandidateProfile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FirstName = "Old",
            LastName = "Name",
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
            Beliefs = ["Healthcare"],
            PartyIds = [newPartyId],
            Elections = [new CandidateElectionDto { ElectionId = electionId, Position = "President" }]
        };

        _repositoryMock.Setup(r => r.GetTrackedByUserIdAsync(userId)).ReturnsAsync(existing);
        _repositoryMock.Setup(r => r.UpdateAsync(existing)).ReturnsAsync(existing);

        var updated = await _sut.UpdateProfileAsync(userId, dto);

        Assert.Equal("New", updated.FirstName);
        Assert.Equal(["Healthcare"], updated.Beliefs);
        Assert.Single(updated.Parties);
        Assert.Equal(newPartyId, updated.Parties[0].Id);
        Assert.Single(updated.ElectionRegistrations);
        Assert.Equal("President", updated.ElectionRegistrations[0].Position);
    }

    [Fact]
    public async Task UpdateProfileAsync_WhenProfileDoesNotExist_ThrowsKeyNotFoundException()
    {
        var userId = Guid.NewGuid();
        _repositoryMock.Setup(r => r.GetTrackedByUserIdAsync(userId)).ReturnsAsync((CandidateProfile?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.UpdateProfileAsync(userId, new CandidateDto()));
    }

    [Fact]
    public async Task DeleteProfileAsync_DeletesWhenFound_AndThrowsWhenMissing()
    {
        var userId = Guid.NewGuid();
        var existing = new CandidateProfile { Id = Guid.NewGuid(), UserId = userId };
        _repositoryMock.SetupSequence(r => r.GetByUserIdAsync(userId))
            .ReturnsAsync(existing)
            .ReturnsAsync((CandidateProfile?)null);

        await _sut.DeleteProfileAsync(userId);
        _repositoryMock.Verify(r => r.DeleteAsync(existing), Times.Once);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.DeleteProfileAsync(userId));
    }

    [Fact]
    public async Task GetProfileLookups_AndIsCandidate_DelegateToRepository()
    {
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var profile = new CandidateProfile { Id = id, UserId = userId };

        _repositoryMock.Setup(r => r.GetProfileByIdAsync(id)).ReturnsAsync(profile);
        _repositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(profile);
        _repositoryMock.Setup(r => r.GetCandidateIdByUserIdAsync(userId)).ReturnsAsync(id);
        _repositoryMock.Setup(r => r.GetCandidateIdByUserIdAsync(Guid.Empty)).ReturnsAsync((Guid?)null);

        Assert.Same(profile, await _sut.GetProfileByIdAsync(id));
        Assert.Same(profile, await _sut.GetProfileByUserIdAsync(userId));
        Assert.True(await _sut.IsCandidateAsync(userId));
        Assert.False(await _sut.IsCandidateAsync(Guid.Empty));
    }

    [Fact]
    public async Task GetAllCandidatesAsync_FiltersByQueryBeliefsElectionScopePositionAndParty()
    {
        var partyA = new PoliticalParty { Id = Guid.NewGuid(), Name = "Green Future" };
        var partyB = new PoliticalParty { Id = Guid.NewGuid(), Name = "Civic Union" };
        var euElection = new Election { Id = Guid.NewGuid(), Title = "EU Parliament 2029", Scope = ElectionScopes.Supranational };
        var nationalElection = new Election { Id = Guid.NewGuid(), Title = "National Vote 2027", Scope = ElectionScopes.National };

        var cand1 = new CandidateProfile
        {
            Id = Guid.NewGuid(),
            FirstName = "Ada",
            LastName = "Lovelace",
            Bio = "Science reformer",
            Agenda = "Clean energy and digital education",
            KeyWords = ["Science"],
            Beliefs = ["Climate Action", "Education"],
            Parties = [partyA],
            ElectionRegistrations = [new CandidateElection { ElectionId = euElection.Id, Election = euElection, Position = "EU Parliament" }]
        };
        var cand2 = new CandidateProfile
        {
            Id = Guid.NewGuid(),
            FirstName = "Alan",
            LastName = "Turing",
            Bio = "Policy analyst",
            Agenda = "Public healthcare and privacy",
            KeyWords = ["Privacy"],
            Beliefs = ["Healthcare", "Digital Rights"],
            Parties = [partyB],
            ElectionRegistrations = [new CandidateElection { ElectionId = nationalElection.Id, Election = nationalElection, Position = "Prime Minister" }]
        };

        _repositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync([cand1, cand2]);

        var all = (await _sut.GetAllCandidatesAsync()).ToList();
        var byBelief = (await _sut.GetAllCandidatesAsync(new CandidateFilterDto { Beliefs = ["Climate Action", "Science"] })).ToList();
        var byElection = (await _sut.GetAllCandidatesAsync(new CandidateFilterDto { ElectionId = nationalElection.Id })).ToList();
        var byScope = (await _sut.GetAllCandidatesAsync(new CandidateFilterDto { Scope = ElectionScopes.Supranational })).ToList();
        var byPosition = (await _sut.GetAllCandidatesAsync(new CandidateFilterDto { Position = "Prime Minister" })).ToList();
        var byParty = (await _sut.GetAllCandidatesAsync(new CandidateFilterDto { PartyId = partyA.Id })).ToList();
        var byQuery = (await _sut.GetAllCandidatesAsync(new CandidateFilterDto { Query = "healthcare" })).ToList();

        Assert.Equal(2, all.Count);
        Assert.Single(byBelief);
        Assert.Equal("Ada", byBelief[0].FirstName);
        Assert.Equal(["Green Future"], byBelief[0].PartyNames);
        Assert.Equal("EU Parliament 2029", byBelief[0].Elections[0].ElectionTitle);

        Assert.Single(byElection);
        Assert.Equal("Alan", byElection[0].FirstName);

        Assert.Single(byScope);
        Assert.Equal("Ada", byScope[0].FirstName);

        Assert.Single(byPosition);
        Assert.Equal("Alan", byPosition[0].FirstName);

        Assert.Single(byParty);
        Assert.Equal("Ada", byParty[0].FirstName);

        Assert.Single(byQuery);
        Assert.Equal("Alan", byQuery[0].FirstName);
    }

    [Fact]
    public async Task GetBeliefPoolAsync_CombinesDefaultsAndCustomCandidateBeliefsDeduplicatedAndSorted()
    {
        _repositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync([
            new CandidateProfile { Id = Guid.NewGuid(), Beliefs = ["Open Science", "education", "  Rural Transit  "] },
            new CandidateProfile { Id = Guid.NewGuid(), Beliefs = ["open science", ""] },
            new CandidateProfile { Id = Guid.NewGuid(), Beliefs = null }
        ]);

        var pool = await _sut.GetBeliefPoolAsync();

        Assert.Contains("Education", pool);
        Assert.Contains("Healthcare", pool);
        Assert.Contains("Open Science", pool);
        Assert.Contains("Rural Transit", pool);
        Assert.Equal(1, pool.Count(b => b.Equals("Open Science", StringComparison.OrdinalIgnoreCase)));
        Assert.Equal(1, pool.Count(b => b.Equals("Education", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public async Task GetAllCandidatesAsync_RandomizesDiscoveryOrderWithoutDroppingCandidates()
    {
        // Arrange: 12 alphabetically ordered candidates
        var ordered = Enumerable.Range(0, 12)
            .Select(i => new CandidateProfile
            {
                Id = Guid.NewGuid(),
                FirstName = $"Candidate{(char)('A' + i)}",
                LastName = "Test",
                Agenda = "Fair civic representation"
            })
            .ToList();

        _repositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(ordered);
        var expectedIds = ordered.Select(c => c.Id).OrderBy(id => id).ToList();

        // Act: fetch multiple discovery lists
        var orders = new HashSet<string>();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var result = (await _sut.GetAllCandidatesAsync()).ToList();
            Assert.Equal(expectedIds, result.Select(c => c.Id).OrderBy(id => id).ToList());
            orders.Add(string.Join(",", result.Select(c => c.FirstName)));
        }

        // Assert: not locked to alphabetical or any single static order (12! = 479,001,600 permutations)
        Assert.True(orders.Count > 1, "Candidate discovery list should be randomized rather than returning a fixed order.");
    }
}

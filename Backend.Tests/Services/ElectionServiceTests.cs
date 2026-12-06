using Backend.Core.DTOs;
using Backend.Core.Interfaces;
using Backend.Core.Models;
using Backend.Core.Services;
using Moq;

namespace Backend.Tests.Services;

public class ElectionServiceTests
{
    private readonly Mock<IElectionRepository> _repositoryMock;
    private readonly ElectionService _sut;

    public ElectionServiceTests()
    {
        _repositoryMock = new Mock<IElectionRepository>();
        _sut = new ElectionService(_repositoryMock.Object);
    }

    [Fact]
    public async Task CreateElectionAsync_WithValidFutureDatesAndMetadata_CreatesNormalizedElection()
    {
        var userId = Guid.NewGuid();
        var dto = new CreateElectionDto
        {
            Title = " Copenhagen Municipal Election ",
            Description = " Local city council and mayor vote. ",
            Scope = "municipal",
            Country = " Denmark ",
            Region = " Capital Region ",
            City = " Copenhagen ",
            Positions = ["Mayor", "City Council", "mayor", " "],
            StartDate = DateTime.UtcNow.AddDays(5),
            EndDate = DateTime.UtcNow.AddDays(10)
        };

        _repositoryMock.Setup(r => r.AddAsync(It.IsAny<Election>())).ReturnsAsync((Election e) => e);

        var result = await _sut.CreateElectionAsync(userId, dto);

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("Copenhagen Municipal Election", result.Title);
        Assert.Equal(ElectionScopes.Municipal, result.Scope);
        Assert.Equal("Denmark", result.Country);
        Assert.Equal("Capital Region", result.Region);
        Assert.Equal("Copenhagen", result.City);
        Assert.Equal(["Mayor", "City Council"], result.Positions);
        Assert.Equal(userId, result.CreatedByUserId);
        Assert.Equal(DateTimeKind.Utc, result.StartDate.Kind);
        Assert.Equal(DateTimeKind.Utc, result.EndDate.Kind);
    }

    [Fact]
    public async Task CreateElectionAsync_WithInvalidScope_ThrowsArgumentException()
    {
        var dto = new CreateElectionDto
        {
            Title = "Bad Scope Election",
            Description = "Testing invalid scope.",
            Scope = "Galactic",
            StartDate = DateTime.UtcNow.AddDays(5),
            EndDate = DateTime.UtcNow.AddDays(10)
        };

        await Assert.ThrowsAsync<ArgumentException>(() => _sut.CreateElectionAsync(Guid.NewGuid(), dto));
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<Election>()), Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreateElectionAsync_WhenEndDateIsNotAfterStartDate_ThrowsArgumentException(int dayOffset)
    {
        var start = DateTime.UtcNow.AddDays(5);
        var dto = new CreateElectionDto
        {
            Title = "Invalid Range Election",
            Description = "End date is before or equal to start date.",
            StartDate = start,
            EndDate = start.AddDays(dayOffset)
        };

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _sut.CreateElectionAsync(Guid.NewGuid(), dto));
        Assert.Contains("end date", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateElectionAsync_WhenStartDateIsInThePast_ThrowsArgumentException()
    {
        var dto = new CreateElectionDto
        {
            Title = "Past Election",
            Description = "Scheduled in the past.",
            StartDate = DateTime.UtcNow.AddDays(-2),
            EndDate = DateTime.UtcNow.AddDays(3)
        };

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _sut.CreateElectionAsync(Guid.NewGuid(), dto));
        Assert.Contains("past", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetElectionByIdAsync_AndGetAllElectionsAsync_ReturnMappedResults()
    {
        var election = new Election
        {
            Id = Guid.NewGuid(),
            Title = "EU Parliament",
            Scope = ElectionScopes.Supranational,
            Positions = ["EU Parliament"]
        };

        _repositoryMock.Setup(r => r.GetByIdAsync(election.Id)).ReturnsAsync(election);
        _repositoryMock.Setup(r => r.GetAllAsync(ElectionScopes.Supranational, null)).ReturnsAsync([election]);

        Assert.Same(election, await _sut.GetElectionByIdAsync(election.Id));
        var list = (await _sut.GetAllElectionsAsync(ElectionScopes.Supranational)).ToList();
        Assert.Single(list);
        Assert.Equal("EU Parliament", list[0].Title);
        Assert.Equal(ElectionScopes.Supranational, list[0].Scope);
    }
}

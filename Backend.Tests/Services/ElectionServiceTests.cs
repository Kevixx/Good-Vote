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
    public async Task CreateElectionAsync_WithValidFutureDates_CreatesElectionInUtc()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var start = DateTime.UtcNow.AddDays(5);
        var end = DateTime.UtcNow.AddDays(10);
        var dto = new CreateElectionDto
        {
            Title = "Municipal Council Election",
            Description = "Local representative election for city council.",
            StartDate = start,
            EndDate = end
        };

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Election>()))
            .ReturnsAsync((Election e) => e);

        // Act
        var result = await _sut.CreateElectionAsync(userId, dto);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(dto.Title, result.Title);
        Assert.Equal(dto.Description, result.Description);
        Assert.Equal(userId, result.CreatedByUserId);
        Assert.Equal(DateTimeKind.Utc, result.StartDate.Kind);
        Assert.Equal(DateTimeKind.Utc, result.EndDate.Kind);
        Assert.Equal(DateTimeKind.Utc, result.CreatedAt.Kind);
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<Election>()), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreateElectionAsync_WhenEndDateIsNotAfterStartDate_ThrowsArgumentException(int dayOffset)
    {
        // Arrange
        var start = DateTime.UtcNow.AddDays(5);
        var dto = new CreateElectionDto
        {
            Title = "Invalid Range Election",
            Description = "End date is before or equal to start date.",
            StartDate = start,
            EndDate = start.AddDays(dayOffset)
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreateElectionAsync(Guid.NewGuid(), dto));
        Assert.Contains("end date", ex.Message, StringComparison.OrdinalIgnoreCase);
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<Election>()), Times.Never);
    }

    [Fact]
    public async Task CreateElectionAsync_WhenStartDateIsInThePast_ThrowsArgumentException()
    {
        // Arrange
        var dto = new CreateElectionDto
        {
            Title = "Past Election",
            Description = "Scheduled in the past.",
            StartDate = DateTime.UtcNow.AddDays(-2),
            EndDate = DateTime.UtcNow.AddDays(3)
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreateElectionAsync(Guid.NewGuid(), dto));
        Assert.Contains("past", ex.Message, StringComparison.OrdinalIgnoreCase);
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<Election>()), Times.Never);
    }

    [Fact]
    public async Task GetElectionByIdAsync_ReturnsElectionWhenFound_AndNullWhenMissing()
    {
        // Arrange
        var existingId = Guid.NewGuid();
        var missingId = Guid.NewGuid();
        var election = new Election { Id = existingId, Title = "National Election" };

        _repositoryMock.Setup(r => r.GetByIdAsync(existingId)).ReturnsAsync(election);
        _repositoryMock.Setup(r => r.GetByIdAsync(missingId)).ReturnsAsync((Election?)null);

        // Act & Assert
        Assert.Same(election, await _sut.GetElectionByIdAsync(existingId));
        Assert.Null(await _sut.GetElectionByIdAsync(missingId));
    }
}

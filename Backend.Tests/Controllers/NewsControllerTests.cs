using Backend.Controllers;
using Backend.Core.DTOs;
using Backend.Core.Models;
using Backend.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Backend.Tests.Controllers;

public class NewsControllerTests
{
    private readonly Mock<INewsService> _serviceMock;
    private readonly NewsController _sut;

    public NewsControllerTests()
    {
        _serviceMock = new Mock<INewsService>();
        _sut = new NewsController(_serviceMock.Object);
    }

    [Fact]
    public async Task GetNews_PassesNullWhenUnfiltered_AndFilterDtoWhenFiltered()
    {
        var candId = Guid.NewGuid();
        var electionId = Guid.NewGuid();
        var items = new List<NewsItemDto> { new() { Id = Guid.NewGuid(), Title = "Vote Passed" } };

        _serviceMock.Setup(s => s.GetNewsAsync(null)).ReturnsAsync(items);
        _serviceMock.Setup(s => s.GetNewsAsync(It.Is<NewsFilterDto>(f =>
            f != null &&
            f.Scope == ElectionScopes.Municipal &&
            f.Country == "Denmark" &&
            f.Region == "Capital" &&
            f.City == "Copenhagen" &&
            f.Type == NewsItemTypes.PoliticalAction &&
            f.CandidateProfileId == candId &&
            f.ElectionId == electionId &&
            f.PromiseRelevantOnly == true))).ReturnsAsync(items);

        Assert.IsType<OkObjectResult>(await _sut.GetNews());
        Assert.IsType<OkObjectResult>(await _sut.GetNews(
            ElectionScopes.Municipal, "Denmark", "Capital", "Copenhagen",
            NewsItemTypes.PoliticalAction, candId, electionId, true));
    }

    [Fact]
    public async Task GetScoreboard_ReturnsOkWithAccountabilityScoreboard()
    {
        var board = new AccountabilityScoreboardDto();
        _serviceMock.Setup(s => s.GetScoreboardAsync()).ReturnsAsync(board);

        var ok = Assert.IsType<OkObjectResult>(await _sut.GetScoreboard());
        Assert.Same(board, ok.Value);
    }

    [Fact]
    public async Task CreateNewsItem_HandlesCreatedBadRequestAndUnauthorized()
    {
        var userId = Guid.NewGuid();
        var dto = new CreateNewsItemDto { Title = "Election Notice", Summary = "Dates published for voting." };
        var createdDto = new NewsItemDto { Id = Guid.NewGuid(), Title = dto.Title };

        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock.Setup(s => s.CreateNewsItemAsync(userId, dto)).ReturnsAsync(createdDto);
        var created = Assert.IsType<CreatedAtActionResult>(await _sut.CreateNewsItem(dto));
        Assert.Same(createdDto, created.Value);

        _serviceMock.Setup(s => s.CreateNewsItemAsync(userId, dto)).ThrowsAsync(new ArgumentException("Invalid input"));
        Assert.IsType<BadRequestObjectResult>(await _sut.CreateNewsItem(dto));

        ControllerTestHelper.AttachUser(_sut, null);
        Assert.IsType<UnauthorizedObjectResult>(await _sut.CreateNewsItem(dto));
    }
}

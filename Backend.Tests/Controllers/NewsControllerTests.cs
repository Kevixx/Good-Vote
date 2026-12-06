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
    private readonly Mock<ILawSummaryService> _summaryServiceMock;
    private readonly NewsController _sut;

    public NewsControllerTests()
    {
        _serviceMock = new Mock<INewsService>();
        _summaryServiceMock = new Mock<ILawSummaryService>();
        _sut = new NewsController(_serviceMock.Object, _summaryServiceMock.Object);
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

    [Fact]
    public async Task ReactToNewsItem_AndSummarizeLaw_HandleAllStatusCodes()
    {
        var userId = Guid.NewGuid();
        var newsId = Guid.NewGuid();
        var reactDto = new ReactToNewsItemDto { ReactionType = ReactionTypes.Support };
        var sumDto = new SummarizeLawRequestDto { Title = "Law", DocumentText = "Long enough legal text for summarization." };

        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock.Setup(s => s.ReactToNewsItemAsync(userId, newsId, reactDto)).ReturnsAsync(new NewsItemDto { Id = newsId });
        Assert.IsType<OkObjectResult>(await _sut.ReactToNewsItem(newsId, reactDto));

        _serviceMock.Setup(s => s.ReactToNewsItemAsync(userId, newsId, reactDto)).ThrowsAsync(new KeyNotFoundException("Not found"));
        Assert.IsType<NotFoundObjectResult>(await _sut.ReactToNewsItem(newsId, reactDto));

        _serviceMock.Setup(s => s.ReactToNewsItemAsync(userId, newsId, reactDto)).ThrowsAsync(new UnauthorizedAccessException("Self vote"));
        var forbidden = Assert.IsType<ObjectResult>(await _sut.ReactToNewsItem(newsId, reactDto));
        Assert.Equal(403, forbidden.StatusCode);

        _serviceMock.Setup(s => s.ReactToNewsItemAsync(userId, newsId, reactDto)).ThrowsAsync(new ArgumentException("Bad type"));
        Assert.IsType<BadRequestObjectResult>(await _sut.ReactToNewsItem(newsId, reactDto));

        _summaryServiceMock.Setup(s => s.SummarizeAsync(sumDto)).ReturnsAsync(new LawSummaryDto { PlainLanguageSummary = "Summary" });
        Assert.IsType<OkObjectResult>(await _sut.SummarizeLaw(sumDto));

        _summaryServiceMock.Setup(s => s.SummarizeAsync(sumDto)).ThrowsAsync(new ArgumentException("Too short"));
        Assert.IsType<BadRequestObjectResult>(await _sut.SummarizeLaw(sumDto));

        ControllerTestHelper.AttachUser(_sut, null);
        Assert.IsType<UnauthorizedObjectResult>(await _sut.ReactToNewsItem(newsId, reactDto));
        Assert.IsType<UnauthorizedObjectResult>(await _sut.SummarizeLaw(sumDto));
    }
}

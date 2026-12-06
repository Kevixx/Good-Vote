using Backend.Controllers;
using Backend.Core.DTOs;
using Backend.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Backend.Tests.Controllers;

public class PromiseControllerTests
{
    private readonly Mock<IPromiseService> _serviceMock;
    private readonly PromiseController _sut;

    public PromiseControllerTests()
    {
        _serviceMock = new Mock<IPromiseService>();
        _sut = new PromiseController(_serviceMock.Object);
    }

    [Fact]
    public async Task GetCandidateScorecard_ReturnsOk()
    {
        var candId = Guid.NewGuid();
        var scorecard = new CandidateScorecardDto { CandidateId = candId, TotalPoints = 12 };
        _serviceMock.Setup(s => s.GetCandidateScorecardAsync(candId)).ReturnsAsync(scorecard);

        var ok = Assert.IsType<OkObjectResult>(await _sut.GetCandidateScorecard(candId));
        Assert.Same(scorecard, ok.Value);
    }

    [Fact]
    public async Task GetMyPromises_ReturnsOkOrUnauthorized()
    {
        var userId = Guid.NewGuid();
        ControllerTestHelper.AttachUser(_sut, userId);
        _serviceMock.Setup(s => s.GetMyPromisesAsync(userId)).ReturnsAsync([new CandidatePromiseDto { Title = "P1" }]);

        Assert.IsType<OkObjectResult>(await _sut.GetMyPromises());

        ControllerTestHelper.AttachUser(_sut, null);
        Assert.IsType<UnauthorizedObjectResult>(await _sut.GetMyPromises());
    }

    [Fact]
    public async Task CreatePromise_HandlesCreatedForbiddenBadRequestAndUnauthorized()
    {
        var userId = Guid.NewGuid();
        var dto = new CreatePromiseDto { Title = "Open Budgets", Details = "Publish line-item budgets." };
        ControllerTestHelper.AttachUser(_sut, userId);

        _serviceMock.Setup(s => s.CreatePromiseAsync(userId, dto)).ReturnsAsync(new CandidatePromiseDto { Id = Guid.NewGuid(), Title = dto.Title });
        Assert.IsType<CreatedAtActionResult>(await _sut.CreatePromise(dto));

        _serviceMock.Setup(s => s.CreatePromiseAsync(userId, dto)).ThrowsAsync(new UnauthorizedAccessException("Not a candidate"));
        var forbidden = Assert.IsType<ObjectResult>(await _sut.CreatePromise(dto));
        Assert.Equal(403, forbidden.StatusCode);

        _serviceMock.Setup(s => s.CreatePromiseAsync(userId, dto)).ThrowsAsync(new ArgumentException("Invalid"));
        Assert.IsType<BadRequestObjectResult>(await _sut.CreatePromise(dto));

        ControllerTestHelper.AttachUser(_sut, null);
        Assert.IsType<UnauthorizedObjectResult>(await _sut.CreatePromise(dto));
    }

    [Fact]
    public async Task UpdatePromiseStatus_HandlesOkNotFoundForbiddenBadRequestAndUnauthorized()
    {
        var userId = Guid.NewGuid();
        var promiseId = Guid.NewGuid();
        var dto = new UpdatePromiseStatusDto { NewStatus = "Fulfilled", Rationale = "Law passed in parliament." };
        ControllerTestHelper.AttachUser(_sut, userId);

        _serviceMock.Setup(s => s.UpdatePromiseStatusAsync(userId, promiseId, dto)).ReturnsAsync(new CandidatePromiseDto { Id = promiseId });
        Assert.IsType<OkObjectResult>(await _sut.UpdatePromiseStatus(promiseId, dto));

        _serviceMock.Setup(s => s.UpdatePromiseStatusAsync(userId, promiseId, dto)).ThrowsAsync(new KeyNotFoundException("Not found"));
        Assert.IsType<NotFoundObjectResult>(await _sut.UpdatePromiseStatus(promiseId, dto));

        _serviceMock.Setup(s => s.UpdatePromiseStatusAsync(userId, promiseId, dto)).ThrowsAsync(new UnauthorizedAccessException("Not owner"));
        var forbidden = Assert.IsType<ObjectResult>(await _sut.UpdatePromiseStatus(promiseId, dto));
        Assert.Equal(403, forbidden.StatusCode);

        _serviceMock.Setup(s => s.UpdatePromiseStatusAsync(userId, promiseId, dto)).ThrowsAsync(new ArgumentException("Bad status"));
        Assert.IsType<BadRequestObjectResult>(await _sut.UpdatePromiseStatus(promiseId, dto));

        ControllerTestHelper.AttachUser(_sut, null);
        Assert.IsType<UnauthorizedObjectResult>(await _sut.UpdatePromiseStatus(promiseId, dto));
    }
}

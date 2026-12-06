using Backend.Core.DTOs;
using Backend.Core.Services;
using Microsoft.Extensions.Configuration;
using Moq;

namespace Backend.Tests.Services;

public class LawSummaryServiceTests
{
    [Fact]
    public async Task SummarizeAsync_WithoutGeminiKey_ReturnsCleanDeterministicPlainLanguageSummary()
    {
        var httpFactory = new Mock<IHttpClientFactory>();
        var config = new ConfigurationBuilder().Build();
        var sut = new LawSummaryService(httpFactory.Object, config);

        var result = await sut.SummarizeAsync(new SummarizeLawRequestDto
        {
            Title = "Clean Urban Transit Act",
            DocumentText = "This law phases out diesel city buses by 2029. It funds 150 electric buses across municipalities. Students receive a 20 percent fare reduction starting next year."
        });

        Assert.Equal("StructuredFallback", result.Engine);
        Assert.Contains("phases out diesel city buses", result.PlainLanguageSummary);
        Assert.NotEmpty(result.KeyImpacts);
    }

    [Fact]
    public async Task SummarizeAsync_WithTooShortText_ThrowsArgumentException()
    {
        var sut = new LawSummaryService(new Mock<IHttpClientFactory>().Object, new ConfigurationBuilder().Build());

        await Assert.ThrowsAsync<ArgumentException>(() =>
            sut.SummarizeAsync(new SummarizeLawRequestDto { Title = "Short", DocumentText = "Too short." }));
    }
}

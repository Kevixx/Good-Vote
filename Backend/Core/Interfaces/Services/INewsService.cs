using Backend.Core.DTOs;

namespace Backend.Core.Services;

public interface INewsService
{
    Task<NewsItemDto> CreateNewsItemAsync(Guid userId, CreateNewsItemDto dto);
    Task<NewsItemDto> ReactToNewsItemAsync(Guid userId, Guid newsItemId, ReactToNewsItemDto dto);
    Task<IEnumerable<NewsItemDto>> GetNewsAsync(NewsFilterDto? filter = null);
    Task<AccountabilityScoreboardDto> GetScoreboardAsync();
}

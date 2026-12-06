using Backend.Core.Models;

namespace Backend.Core.Interfaces;

public interface INewsRepository
{
    Task<NewsItem> AddAsync(NewsItem item);
    Task<NewsItem?> GetByIdAsync(Guid id);
    Task<NewsItem?> GetTrackedByIdAsync(Guid id);
    Task<NewsItem?> GetByExternalSourceAsync(string sourceName, string externalSourceId);
    Task<IEnumerable<NewsItem>> GetAllAsync();
    Task<NewsItem> SaveReactionAsync(Guid newsItemId, NewsItemReaction? existingReaction, NewsItemReaction? newReaction, bool removeExisting);
}

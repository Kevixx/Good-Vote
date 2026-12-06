using Backend.Core.Models;

namespace Backend.Core.Interfaces;

public interface INewsRepository
{
    Task<NewsItem> AddAsync(NewsItem item);
    Task<NewsItem?> GetByIdAsync(Guid id);
    Task<IEnumerable<NewsItem>> GetAllAsync();
}

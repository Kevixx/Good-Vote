using Backend.Core.Interfaces;
using Backend.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Database.Repositories;

public class NewsRepository : INewsRepository
{
    private readonly AppDbContext _context;

    public NewsRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<NewsItem> AddAsync(NewsItem item)
    {
        _context.NewsItems.Add(item);
        await _context.SaveChangesAsync();

        return await _context.NewsItems
            .Include(n => n.CandidateProfile)
            .Include(n => n.Election)
            .AsNoTracking()
            .FirstAsync(n => n.Id == item.Id);
    }

    public async Task<NewsItem?> GetByIdAsync(Guid id)
    {
        return await _context.NewsItems
            .Include(n => n.CandidateProfile)
            .Include(n => n.Election)
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.Id == id);
    }

    public async Task<IEnumerable<NewsItem>> GetAllAsync()
    {
        return await _context.NewsItems
            .Include(n => n.CandidateProfile)
            .Include(n => n.Election)
            .AsNoTracking()
            .OrderByDescending(n => n.PublishedAt)
            .ToListAsync();
    }
}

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

        return await QueryWithIncludes()
            .AsNoTracking()
            .FirstAsync(n => n.Id == item.Id);
    }

    public async Task<NewsItem?> GetByIdAsync(Guid id)
    {
        return await QueryWithIncludes()
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.Id == id);
    }

    public async Task<NewsItem?> GetTrackedByIdAsync(Guid id)
    {
        return await QueryWithIncludes()
            .FirstOrDefaultAsync(n => n.Id == id);
    }

    public async Task<NewsItem?> GetByExternalSourceAsync(string sourceName, string externalSourceId)
    {
        return await _context.NewsItems
            .AsNoTracking()
            .FirstOrDefaultAsync(n =>
                n.SourceName == sourceName &&
                n.ExternalSourceId == externalSourceId);
    }

    public async Task<IEnumerable<NewsItem>> GetAllAsync()
    {
        return await QueryWithIncludes()
            .AsNoTracking()
            .OrderByDescending(n => n.PublishedAt)
            .ToListAsync();
    }

    public async Task<NewsItem> SaveReactionAsync(
        Guid newsItemId,
        NewsItemReaction? existingReaction,
        NewsItemReaction? newReaction,
        bool removeExisting)
    {
        if (removeExisting && existingReaction != null)
        {
            _context.NewsItemReactions.Remove(existingReaction);
        }
        else if (newReaction != null)
        {
            _context.NewsItemReactions.Add(newReaction);
        }

        await _context.SaveChangesAsync();

        return await QueryWithIncludes()
            .AsNoTracking()
            .FirstAsync(n => n.Id == newsItemId);
    }

    private IQueryable<NewsItem> QueryWithIncludes()
    {
        return _context.NewsItems
            .Include(n => n.CandidateProfile)
            .Include(n => n.Election)
            .Include(n => n.PoliticianAttachments)
                .ThenInclude(a => a.CandidateProfile)
            .Include(n => n.Reactions);
    }
}

using Backend.Core.Interfaces;
using Backend.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Database.Repositories;

public class PromiseRepository : IPromiseRepository
{
    private readonly AppDbContext _context;

    public PromiseRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<CandidatePromise> AddAsync(CandidatePromise promise)
    {
        _context.CandidatePromises.Add(promise);
        await _context.SaveChangesAsync();

        return await _context.CandidatePromises
            .Include(p => p.Election)
            .Include(p => p.StatusHistory)
            .AsNoTracking()
            .FirstAsync(p => p.Id == promise.Id);
    }

    public async Task<CandidatePromise?> GetTrackedByIdAsync(Guid id)
    {
        return await _context.CandidatePromises
            .Include(p => p.CandidateProfile)
            .Include(p => p.Election)
            .Include(p => p.StatusHistory)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<IEnumerable<CandidatePromise>> GetByCandidateIdAsync(Guid candidateProfileId)
    {
        return await _context.CandidatePromises
            .Include(p => p.Election)
            .Include(p => p.StatusHistory)
            .AsNoTracking()
            .Where(p => p.CandidateProfileId == candidateProfileId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<CandidatePromise> UpdateWithHistoryAsync(CandidatePromise promise, PromiseStatusUpdate statusUpdate)
    {
        _context.PromiseStatusUpdates.Add(statusUpdate);
        await _context.SaveChangesAsync();

        return await _context.CandidatePromises
            .Include(p => p.Election)
            .Include(p => p.StatusHistory)
            .AsNoTracking()
            .FirstAsync(p => p.Id == promise.Id);
    }
}

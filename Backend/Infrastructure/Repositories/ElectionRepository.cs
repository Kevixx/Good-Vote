using Backend.Core.Interfaces;
using Backend.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Database.Repositories;

public class ElectionRepository : IElectionRepository
{
    private readonly AppDbContext _context;

    public ElectionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Election> AddAsync(Election election)
    {
        _context.Elections.Add(election);
        await _context.SaveChangesAsync();
        return election;
    }

    public async Task<Election?> GetByIdAsync(Guid id)
    {
        return await _context.Elections
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<IEnumerable<Election>> GetAllAsync(string? scope = null, string? country = null)
    {
        var query = _context.Elections.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(scope))
        {
            var normalizedScope = scope.Trim().ToLower();
            query = query.Where(e => e.Scope.ToLower() == normalizedScope);
        }

        if (!string.IsNullOrWhiteSpace(country))
        {
            var normalizedCountry = country.Trim().ToLower();
            query = query.Where(e => e.Country != null && e.Country.ToLower() == normalizedCountry);
        }

        return await query
            .OrderBy(e => e.StartDate)
            .ToListAsync();
    }
}

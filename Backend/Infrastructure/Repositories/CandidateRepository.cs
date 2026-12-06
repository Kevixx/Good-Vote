using Backend.Core.Interfaces;
using Backend.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Database.Repositories;

public class CandidateRepository : ICandidateRepository
{
    private readonly AppDbContext _context;

    public CandidateRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<CandidateProfile?> GetProfileByIdAsync(Guid id)
    {
        return await _context.CandidateProfiles
            .Include(c => c.Parties)
            .Include(c => c.ElectionRegistrations)
                .ThenInclude(er => er.Election)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<CandidateProfile?> GetByUserIdAsync(Guid userId)
    {
        return await _context.CandidateProfiles
            .Include(c => c.Parties)
            .Include(c => c.ElectionRegistrations)
                .ThenInclude(er => er.Election)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == userId);
    }

    public async Task<IEnumerable<CandidateProfile>> GetAllAsync()
    {
        return await _context.CandidateProfiles
            .Include(c => c.Parties)
            .Include(c => c.ElectionRegistrations)
                .ThenInclude(er => er.Election)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<CandidateProfile?> GetTrackedByUserIdAsync(Guid userId)
    {
        return await _context.CandidateProfiles
            .Include(c => c.Parties)
            .Include(c => c.ElectionRegistrations)
                .ThenInclude(er => er.Election)
            .FirstOrDefaultAsync(c => c.UserId == userId);
    }

    public async Task<CandidateProfile> AddAsync(CandidateProfile profile)
    {
        AttachUniqueParties(profile);

        _context.CandidateProfiles.Add(profile);
        await _context.SaveChangesAsync();

        return profile;
    }

    public async Task<CandidateProfile> UpdateAsync(CandidateProfile profile)
    {
        AttachUniqueParties(profile);
        await _context.SaveChangesAsync();
        return profile;
    }

    public async Task DeleteAsync(CandidateProfile profile)
    {
        _context.CandidateProfiles.Remove(profile);
        await _context.SaveChangesAsync();
    }

    public async Task<Guid?> GetCandidateIdByUserIdAsync(Guid userId)
    {
        var profile = await _context.CandidateProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == userId);

        return profile?.Id;
    }

    private void AttachUniqueParties(CandidateProfile profile)
    {
        if (!profile.Parties.Any()) return;

        var previousAutoDetect = _context.ChangeTracker.AutoDetectChangesEnabled;
        _context.ChangeTracker.AutoDetectChangesEnabled = false;
        try
        {
            var trackedById = _context.ChangeTracker.Entries<PoliticalParty>()
                .ToDictionary(e => e.Entity.Id, e => e.Entity);

            var resolvedParties = new List<PoliticalParty>();
            foreach (var party in profile.Parties)
            {
                if (trackedById.TryGetValue(party.Id, out var existing))
                {
                    resolvedParties.Add(existing);
                }
                else
                {
                    _context.PoliticalParties.Attach(party);
                    trackedById[party.Id] = party;
                    resolvedParties.Add(party);
                }
            }

            profile.Parties.Clear();
            profile.Parties.AddRange(resolvedParties);
        }
        finally
        {
            _context.ChangeTracker.AutoDetectChangesEnabled = previousAutoDetect;
        }
    }
}

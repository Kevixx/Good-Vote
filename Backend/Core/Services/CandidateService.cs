using System.Security.Cryptography;
using Backend.Core.DTOs;
using Backend.Core.Interfaces;
using Backend.Core.Models;

namespace Backend.Core.Services;

public class CandidateService : ICandidateService
{
    private readonly ICandidateRepository _repository;
    private readonly IAuditService? _auditService;

    public CandidateService(ICandidateRepository repository, IAuditService? auditService = null)
    {
        _repository = repository;
        _auditService = auditService;
    }

    public async Task<CandidateProfile> CreateProfileAsync(Guid userId, CreateCandidateDto dto)
    {
        var existingProfile = await _repository.GetByUserIdAsync(userId);
        if (existingProfile != null)
        {
            throw new InvalidOperationException("You already have a candidate profile registered.");
        }

        var profileId = Guid.NewGuid();
        var newProfile = new CandidateProfile
        {
            Id = profileId,
            UserId = userId,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Bio = dto.Bio,
            LinkedInUrl = dto.LinkedInUrl,
            Agenda = dto.Agenda,
            KeyWords = NormalizeTags(dto.KeyWords),
            Beliefs = NormalizeTags(dto.Beliefs),
            CreatedAt = DateTime.UtcNow
        };

        foreach (var partyId in dto.PartyIds.Distinct())
        {
            newProfile.Parties.Add(new PoliticalParty { Id = partyId });
        }

        foreach (var registration in DeduplicateRegistrations(dto.Elections))
        {
            newProfile.ElectionRegistrations.Add(new CandidateElection
            {
                Id = Guid.NewGuid(),
                CandidateProfileId = profileId,
                ElectionId = registration.ElectionId,
                Position = registration.Position,
                RegisteredAt = DateTime.UtcNow
            });
        }

        var saved = await _repository.AddAsync(newProfile);
        if (_auditService != null)
        {
            await _auditService.RecordAsync(
                "Candidate.Created",
                nameof(CandidateProfile),
                saved.Id.ToString(),
                actorUserId: userId,
                details: $"Registered candidate profile with {saved.Beliefs?.Count ?? 0} beliefs and {saved.ElectionRegistrations.Count} election entries");
        }
        return saved;
    }

    public async Task<CandidateProfile> UpdateProfileAsync(Guid userId, CandidateDto dto)
    {
        var existingProfile = await _repository.GetTrackedByUserIdAsync(userId);
        if (existingProfile == null)
        {
            throw new KeyNotFoundException("Candidate profile not found.");
        }

        existingProfile.FirstName = dto.FirstName;
        existingProfile.LastName = dto.LastName;
        existingProfile.Bio = dto.Bio;
        existingProfile.LinkedInUrl = dto.LinkedInUrl;
        existingProfile.Agenda = dto.Agenda;
        existingProfile.KeyWords = NormalizeTags(dto.KeyWords);
        existingProfile.Beliefs = NormalizeTags(dto.Beliefs);

        existingProfile.Parties.Clear();
        foreach (var partyId in dto.PartyIds.Distinct())
        {
            existingProfile.Parties.Add(new PoliticalParty { Id = partyId });
        }

        existingProfile.ElectionRegistrations.Clear();
        var registrations = dto.Elections
            .Select(e => new RegisterCandidateElectionDto
            {
                ElectionId = e.ElectionId,
                Position = e.Position
            });

        foreach (var registration in DeduplicateRegistrations(registrations))
        {
            existingProfile.ElectionRegistrations.Add(new CandidateElection
            {
                Id = Guid.NewGuid(),
                CandidateProfileId = existingProfile.Id,
                ElectionId = registration.ElectionId,
                Position = registration.Position,
                RegisteredAt = DateTime.UtcNow
            });
        }

        var updated = await _repository.UpdateAsync(existingProfile);
        if (_auditService != null)
        {
            await _auditService.RecordAsync(
                "Candidate.Updated",
                nameof(CandidateProfile),
                updated.Id.ToString(),
                actorUserId: userId,
                details: $"Updated candidate profile ({updated.Beliefs?.Count ?? 0} beliefs, {updated.Parties.Count} parties)");
        }
        return updated;
    }

    public async Task DeleteProfileAsync(Guid userId)
    {
        var existingProfile = await _repository.GetByUserIdAsync(userId)
            ?? throw new KeyNotFoundException("Candidate profile not found.");
        await _repository.DeleteAsync(existingProfile);
        if (_auditService != null)
        {
            await _auditService.RecordAsync(
                "Candidate.Deleted",
                nameof(CandidateProfile),
                existingProfile.Id.ToString(),
                actorUserId: userId,
                details: "Deleted candidate profile");
        }
    }

    public async Task<CandidateProfile?> GetProfileByIdAsync(Guid id)
    {
        return await _repository.GetProfileByIdAsync(id);
    }

    public async Task<CandidateProfile?> GetProfileByUserIdAsync(Guid userId)
    {
        return await _repository.GetByUserIdAsync(userId);
    }

    public async Task<IEnumerable<CandidateDto>> GetAllCandidatesAsync(CandidateFilterDto? filter = null)
    {
        var profiles = await _repository.GetAllAsync();

        if (filter != null)
        {
            profiles = ApplyFilter(profiles, filter);
        }

        return ShuffleUnbiased(profiles.Select(MapToDto));
    }

    /// <summary>
    /// Cryptographically unbiased Fisher–Yates shuffle so candidate discovery never favors
    /// alphabetical position, registration order, or any fixed sort bias.
    /// </summary>
    public static List<T> ShuffleUnbiased<T>(IEnumerable<T> items)
    {
        var list = items.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    public async Task<IReadOnlyList<string>> GetBeliefPoolAsync()
    {
        var profiles = await _repository.GetAllAsync();
        var pool = new HashSet<string>(BeliefCatalog.Defaults, StringComparer.OrdinalIgnoreCase);

        foreach (var profile in profiles)
        {
            if (profile.Beliefs == null) continue;
            foreach (var belief in profile.Beliefs)
            {
                var trimmed = belief?.Trim();
                if (!string.IsNullOrWhiteSpace(trimmed))
                {
                    pool.Add(trimmed);
                }
            }
        }

        return pool.OrderBy(b => b, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<bool> IsCandidateAsync(Guid userId)
    {
        var candidateId = await _repository.GetCandidateIdByUserIdAsync(userId);
        return candidateId != null;
    }

    public static CandidateDto MapToDto(CandidateProfile profile)
    {
        return new CandidateDto
        {
            Id = profile.Id,
            FirstName = profile.FirstName,
            LastName = profile.LastName,
            Bio = profile.Bio,
            LinkedInUrl = profile.LinkedInUrl,
            Agenda = profile.Agenda,
            KeyWords = profile.KeyWords ?? [],
            Beliefs = profile.Beliefs ?? [],
            PartyIds = profile.Parties?.Select(p => p.Id).ToList() ?? [],
            PartyNames = profile.Parties?.Select(p => p.Name).Where(n => !string.IsNullOrWhiteSpace(n)).ToList() ?? [],
            Elections = profile.ElectionRegistrations?
                .Select(er => new CandidateElectionDto
                {
                    ElectionId = er.ElectionId,
                    ElectionTitle = er.Election?.Title ?? string.Empty,
                    ElectionScope = er.Election?.Scope ?? string.Empty,
                    Position = er.Position
                })
                .ToList() ?? []
        };
    }

    private static IEnumerable<CandidateProfile> ApplyFilter(
        IEnumerable<CandidateProfile> profiles,
        CandidateFilterDto filter)
    {
        var filtered = profiles;

        if (!string.IsNullOrWhiteSpace(filter.Query))
        {
            var term = filter.Query.Trim();
            filtered = filtered.Where(p =>
                $"{p.FirstName} {p.LastName}".Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (p.Bio?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                p.Agenda.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (p.KeyWords?.Any(k => k.Contains(term, StringComparison.OrdinalIgnoreCase)) ?? false) ||
                (p.Beliefs?.Any(b => b.Contains(term, StringComparison.OrdinalIgnoreCase)) ?? false) ||
                (p.Parties?.Any(party => party.Name.Contains(term, StringComparison.OrdinalIgnoreCase)) ?? false) ||
                (p.ElectionRegistrations?.Any(er =>
                    er.Position.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (er.Election?.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)) ?? false));
        }

        if (filter.Beliefs is { Count: > 0 })
        {
            var requiredBeliefs = filter.Beliefs
                .Where(b => !string.IsNullOrWhiteSpace(b))
                .Select(b => b.Trim())
                .ToList();

            if (requiredBeliefs.Count > 0)
            {
                filtered = filtered.Where(p =>
                {
                    var candidateTags = (p.Beliefs ?? [])
                        .Concat(p.KeyWords ?? []);
                    return requiredBeliefs.All(req =>
                        candidateTags.Any(tag => tag.Equals(req, StringComparison.OrdinalIgnoreCase)));
                });
            }
        }

        if (filter.ElectionId.HasValue)
        {
            var electionId = filter.ElectionId.Value;
            filtered = filtered.Where(p =>
                p.ElectionRegistrations?.Any(er => er.ElectionId == electionId) ?? false);
        }

        if (!string.IsNullOrWhiteSpace(filter.Scope))
        {
            var scope = filter.Scope.Trim();
            filtered = filtered.Where(p =>
                p.ElectionRegistrations?.Any(er =>
                    er.Election != null &&
                    er.Election.Scope.Equals(scope, StringComparison.OrdinalIgnoreCase)) ?? false);
        }

        if (!string.IsNullOrWhiteSpace(filter.Position))
        {
            var position = filter.Position.Trim();
            filtered = filtered.Where(p =>
                p.ElectionRegistrations?.Any(er =>
                    er.Position.Equals(position, StringComparison.OrdinalIgnoreCase)) ?? false);
        }

        if (filter.PartyId.HasValue)
        {
            var partyId = filter.PartyId.Value;
            filtered = filtered.Where(p =>
                p.Parties?.Any(party => party.Id == partyId) ?? false);
        }

        return filtered;
    }

    private static List<string> NormalizeTags(List<string>? tags)
    {
        if (tags == null) return [];

        return tags
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static IEnumerable<RegisterCandidateElectionDto> DeduplicateRegistrations(
        IEnumerable<RegisterCandidateElectionDto>? registrations)
    {
        if (registrations == null) return [];

        return registrations
            .Where(r => r.ElectionId != Guid.Empty && !string.IsNullOrWhiteSpace(r.Position))
            .Select(r => new RegisterCandidateElectionDto
            {
                ElectionId = r.ElectionId,
                Position = r.Position.Trim()
            })
            .DistinctBy(r => (r.ElectionId, r.Position.ToLowerInvariant()));
    }
}

using Backend.Core.Interfaces;
using Backend.Core.Models;
using Backend.Core.DTOs;

namespace Backend.Core.Services;

public class PartyService : IPartyService
{
    private readonly ICandidateRepository _candidateRepo;
    private readonly IPartyRepository _partyRepo;
    private readonly IAuditService? _auditService;

    public PartyService(
        ICandidateRepository candidateRepo,
        IPartyRepository partyRepo,
        IAuditService? auditService = null)
    {
        _candidateRepo = candidateRepo;
        _partyRepo = partyRepo;
        _auditService = auditService;
    }

    public async Task<PoliticalParty> CreatePartyAsync(Guid userId, CreatePartyDto dto)
    {
        var candidateProfile = await _candidateRepo.GetByUserIdAsync(userId);
        if (candidateProfile == null)
        {
            throw new UnauthorizedAccessException("You must have a registered Candidate Profile to create a party.");
        }

        var newParty = new PoliticalParty
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            Description = dto.Description,
            FounderCandidateId = candidateProfile.Id,
            CreatedAt = DateTime.UtcNow
        };

        var savedParty = await _partyRepo.AddAsync(newParty);

        candidateProfile.Parties.Add(savedParty);
        await _candidateRepo.UpdateAsync(candidateProfile);

        if (_auditService != null)
        {
            await _auditService.RecordAsync(
                "Party.Created",
                nameof(PoliticalParty),
                savedParty.Id.ToString(),
                actorUserId: userId,
                details: $"Founded political party '{savedParty.Name}'");
        }

        return savedParty;
    }

    public async Task<PoliticalParty?> GetPartyByIdAsync(Guid id)
    {
        return await _partyRepo.GetByIdAsync(id);
    }

    public async Task<IEnumerable<PartyDto>> GetAllPartiesAsync()
    {
        var parties = await _partyRepo.GetAllAsync();
        return parties.Select(p => new PartyDto
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description,
            FounderCandidateId = p.FounderCandidateId,
            CreatedAt = p.CreatedAt
        });
    }
}

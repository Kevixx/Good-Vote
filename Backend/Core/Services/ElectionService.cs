using Backend.Core.Interfaces;
using Backend.Core.Models;
using Backend.Core.DTOs;

namespace Backend.Core.Services;

public class ElectionService : IElectionService
{
    private readonly IElectionRepository _repository;
    private readonly IAuditService? _auditService;

    public ElectionService(IElectionRepository repository, IAuditService? auditService = null)
    {
        _repository = repository;
        _auditService = auditService;
    }

    public async Task<Election> CreateElectionAsync(Guid userId, CreateElectionDto dto)
    {
        if (dto.StartDate >= dto.EndDate)
        {
            throw new ArgumentException("The election end date must be after the start date.");
        }

        if (dto.StartDate < DateTime.UtcNow)
        {
            throw new ArgumentException("Elections cannot be scheduled in the past.");
        }

        var scope = string.IsNullOrWhiteSpace(dto.Scope)
            ? ElectionScopes.National
            : ElectionScopes.Normalize(dto.Scope)
              ?? throw new ArgumentException($"Invalid election scope '{dto.Scope}'. Allowed values: {string.Join(", ", ElectionScopes.Allowed)}.");

        var positions = (dto.Positions ?? [])
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var newElection = new Election
        {
            Id = Guid.NewGuid(),
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            Scope = scope,
            Country = string.IsNullOrWhiteSpace(dto.Country) ? null : dto.Country.Trim(),
            Region = string.IsNullOrWhiteSpace(dto.Region) ? null : dto.Region.Trim(),
            City = string.IsNullOrWhiteSpace(dto.City) ? null : dto.City.Trim(),
            Positions = positions,
            StartDate = dto.StartDate.ToUniversalTime(),
            EndDate = dto.EndDate.ToUniversalTime(),
            CreatedByUserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        var saved = await _repository.AddAsync(newElection);
        if (_auditService != null)
        {
            await _auditService.RecordAsync(
                "Election.Created",
                nameof(Election),
                saved.Id.ToString(),
                actorUserId: userId,
                details: $"Scheduled {saved.Scope} election '{saved.Title}'");
        }
        return saved;
    }

    public async Task<Election?> GetElectionByIdAsync(Guid id)
    {
        return await _repository.GetByIdAsync(id);
    }

    public async Task<IEnumerable<ElectionDto>> GetAllElectionsAsync(string? scope = null, string? country = null)
    {
        var elections = await _repository.GetAllAsync(scope, country);
        return elections.Select(MapToDto);
    }

    public static ElectionDto MapToDto(Election election)
    {
        return new ElectionDto
        {
            Id = election.Id,
            Title = election.Title,
            Description = election.Description,
            Scope = election.Scope,
            Country = election.Country,
            Region = election.Region,
            City = election.City,
            Positions = election.Positions ?? [],
            StartDate = election.StartDate,
            EndDate = election.EndDate,
            CreatedAt = election.CreatedAt
        };
    }
}

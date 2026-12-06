using Backend.Core.DTOs;
using Backend.Core.Interfaces;
using Backend.Core.Models;

namespace Backend.Core.Services;

public class PromiseService : IPromiseService
{
    private readonly IPromiseRepository _promiseRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly INewsRepository _newsRepository;
    private readonly IAuditService? _auditService;

    public PromiseService(
        IPromiseRepository promiseRepository,
        ICandidateRepository candidateRepository,
        INewsRepository newsRepository,
        IAuditService? auditService = null)
    {
        _promiseRepository = promiseRepository;
        _candidateRepository = candidateRepository;
        _newsRepository = newsRepository;
        _auditService = auditService;
    }

    public async Task<CandidatePromiseDto> CreatePromiseAsync(Guid userId, CreatePromiseDto dto)
    {
        var candidate = await _candidateRepository.GetByUserIdAsync(userId)
            ?? throw new UnauthorizedAccessException("You must have a registered Candidate Profile to publish promises.");

        if (string.IsNullOrWhiteSpace(dto.Title) || dto.Title.Trim().Length < 5)
            throw new ArgumentException("Promise title must be at least 5 characters long.");

        if (string.IsNullOrWhiteSpace(dto.Details) || dto.Details.Trim().Length < 15)
            throw new ArgumentException("Promise details must be at least 15 characters long.");

        var now = DateTime.UtcNow;
        var entity = new CandidatePromise
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidate.Id,
            ElectionId = dto.ElectionId,
            Title = dto.Title.Trim(),
            Details = dto.Details.Trim(),
            Topic = string.IsNullOrWhiteSpace(dto.Topic) ? "General" : dto.Topic.Trim(),
            Status = PromiseStatuses.Proposed,
            TargetDate = dto.TargetDate?.ToUniversalTime(),
            CreatedAt = now,
            UpdatedAt = now
        };

        var saved = await _promiseRepository.AddAsync(entity);
        if (_auditService != null)
        {
            await _auditService.RecordAsync(
                "Promise.Created",
                nameof(CandidatePromise),
                saved.Id.ToString(),
                actorUserId: userId,
                details: $"Published promise '{saved.Title}'");
        }
        return MapToDto(saved);
    }

    public async Task<CandidatePromiseDto> UpdatePromiseStatusAsync(Guid userId, Guid promiseId, UpdatePromiseStatusDto dto)
    {
        var promise = await _promiseRepository.GetTrackedByIdAsync(promiseId)
            ?? throw new KeyNotFoundException("Promise not found.");

        if (promise.CandidateProfile.UserId != userId)
            throw new UnauthorizedAccessException("You can only update status for your own promises.");

        var normalizedStatus = PromiseStatuses.Normalize(dto.NewStatus)
            ?? throw new ArgumentException($"Invalid promise status '{dto.NewStatus}'. Allowed: {string.Join(", ", PromiseStatuses.Allowed)}.");

        if (string.IsNullOrWhiteSpace(dto.Rationale) || dto.Rationale.Trim().Length < 10)
            throw new ArgumentException("A rationale of at least 10 characters is required when updating promise status.");

        if (promise.Status.Equals(normalizedStatus, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"Promise is already in '{normalizedStatus}' status.");

        var now = DateTime.UtcNow;
        var statusUpdate = new PromiseStatusUpdate
        {
            Id = Guid.NewGuid(),
            CandidatePromiseId = promise.Id,
            PreviousStatus = promise.Status,
            NewStatus = normalizedStatus,
            Rationale = dto.Rationale.Trim(),
            EvidenceUrl = string.IsNullOrWhiteSpace(dto.EvidenceUrl) ? null : dto.EvidenceUrl.Trim(),
            UpdatedByUserId = userId,
            ChangedAt = now
        };

        promise.Status = normalizedStatus;
        promise.UpdatedAt = now;

        var updated = await _promiseRepository.UpdateWithHistoryAsync(promise, statusUpdate);

        // Automatically record scored accountability ledger entry for terminal outcomes
        if (normalizedStatus is PromiseStatuses.Fulfilled or PromiseStatuses.Broken)
        {
            var outcome = normalizedStatus == PromiseStatuses.Fulfilled
                ? ActionOutcomes.Positive
                : ActionOutcomes.Negative;

            var (basePoints, multiplier, awardedPoints) = AccountabilityScoring.Calculate(
                NewsItemTypes.PromiseUpdate,
                outcome,
                promise.CandidateProfileId,
                isRelevantToPromise: true);

            await _newsRepository.AddAsync(new NewsItem
            {
                Id = Guid.NewGuid(),
                Title = $"{normalizedStatus}: {promise.Title}",
                Summary = statusUpdate.Rationale,
                Type = NewsItemTypes.PromiseUpdate,
                Outcome = outcome,
                Scope = promise.Election?.Scope ?? ElectionScopes.National,
                Country = promise.Election?.Country,
                Region = promise.Election?.Region,
                City = promise.Election?.City,
                IsRelevantToPromise = true,
                PromiseReference = promise.Title,
                SourceUrl = statusUpdate.EvidenceUrl,
                BasePoints = basePoints,
                PromiseMultiplier = multiplier,
                AwardedPoints = awardedPoints,
                CandidateProfileId = promise.CandidateProfileId,
                ElectionId = promise.ElectionId,
                CreatedByUserId = userId,
                PublishedAt = now
            });
        }

        if (_auditService != null)
        {
            await _auditService.RecordAsync(
                "Promise.StatusUpdated",
                nameof(CandidatePromise),
                updated.Id.ToString(),
                actorUserId: userId,
                details: $"Status changed from '{statusUpdate.PreviousStatus}' to '{statusUpdate.NewStatus}'");
        }

        return MapToDto(updated);
    }

    public async Task<IEnumerable<CandidatePromiseDto>> GetMyPromisesAsync(Guid userId)
    {
        var candidate = await _candidateRepository.GetByUserIdAsync(userId);
        if (candidate == null) return [];

        var promises = await _promiseRepository.GetByCandidateIdAsync(candidate.Id);
        return promises.Select(MapToDto);
    }

    public async Task<CandidateScorecardDto> GetCandidateScorecardAsync(Guid candidateProfileId)
    {
        var promises = (await _promiseRepository.GetByCandidateIdAsync(candidateProfileId)).ToList();
        var allNews = (await _newsRepository.GetAllAsync()).ToList();

        var (totalPoints, _, _) = NewsService.ComputeCandidateMetrics(candidateProfileId, allNews);

        var candidateActions = allNews
            .Where(n =>
                n.Type != NewsItemTypes.ElectionAnnouncement &&
                (n.CandidateProfileId == candidateProfileId ||
                 n.PoliticianAttachments.Any(a => a.CandidateProfileId == candidateProfileId)))
            .OrderByDescending(n => n.PublishedAt)
            .ToList();

        var fulfilled = promises.Count(p => p.Status == PromiseStatuses.Fulfilled);
        var inProgress = promises.Count(p => p.Status == PromiseStatuses.InProgress);
        var proposed = promises.Count(p => p.Status == PromiseStatuses.Proposed);
        var compromised = promises.Count(p => p.Status == PromiseStatuses.Compromised);
        var broken = promises.Count(p => p.Status == PromiseStatuses.Broken);
        var decidedCount = fulfilled + compromised + broken;

        return new CandidateScorecardDto
        {
            CandidateId = candidateProfileId,
            TotalPoints = totalPoints,
            TotalPromises = promises.Count,
            FulfilledCount = fulfilled,
            InProgressCount = inProgress,
            ProposedCount = proposed,
            CompromisedCount = compromised,
            BrokenCount = broken,
            FulfillmentRatePercent = decidedCount > 0
                ? Math.Round((double)fulfilled / decidedCount * 100.0, 1)
                : 0.0,
            Promises = promises.Select(MapToDto).ToList(),
            RecentActions = candidateActions.Take(10).Select(NewsService.MapToDto).ToList()
        };
    }

    public static CandidatePromiseDto MapToDto(CandidatePromise promise)
    {
        return new CandidatePromiseDto
        {
            Id = promise.Id,
            CandidateProfileId = promise.CandidateProfileId,
            ElectionId = promise.ElectionId,
            ElectionTitle = promise.Election?.Title,
            Title = promise.Title,
            Details = promise.Details,
            Topic = promise.Topic,
            Status = promise.Status,
            TargetDate = promise.TargetDate,
            CreatedAt = promise.CreatedAt,
            UpdatedAt = promise.UpdatedAt,
            StatusHistory = (promise.StatusHistory ?? [])
                .OrderByDescending(h => h.ChangedAt)
                .Select(h => new PromiseStatusUpdateDto
                {
                    Id = h.Id,
                    PreviousStatus = h.PreviousStatus,
                    NewStatus = h.NewStatus,
                    Rationale = h.Rationale,
                    EvidenceUrl = h.EvidenceUrl,
                    ChangedAt = h.ChangedAt
                })
                .ToList()
        };
    }
}

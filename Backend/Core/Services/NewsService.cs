using Backend.Core.DTOs;
using Backend.Core.Interfaces;
using Backend.Core.Models;

namespace Backend.Core.Services;

public class NewsService : INewsService
{
    private readonly INewsRepository _newsRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IPartyRepository _partyRepository;
    private readonly ILawSummaryService? _lawSummaryService;
    private readonly IAuditService? _auditService;

    public NewsService(
        INewsRepository newsRepository,
        ICandidateRepository candidateRepository,
        IPartyRepository partyRepository,
        ILawSummaryService? lawSummaryService = null,
        IAuditService? auditService = null)
    {
        _newsRepository = newsRepository;
        _candidateRepository = candidateRepository;
        _partyRepository = partyRepository;
        _lawSummaryService = lawSummaryService;
        _auditService = auditService;
    }

    public async Task<NewsItemDto> CreateNewsItemAsync(Guid userId, CreateNewsItemDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title) || dto.Title.Trim().Length < 5)
            throw new ArgumentException("Title must be at least 5 characters long.");

        if (string.IsNullOrWhiteSpace(dto.Summary) || dto.Summary.Trim().Length < 15)
            throw new ArgumentException("Summary must be at least 15 characters long.");

        var normalizedType = NewsItemTypes.Normalize(dto.Type)
            ?? throw new ArgumentException($"Invalid news type '{dto.Type}'. Allowed: {string.Join(", ", NewsItemTypes.Allowed)}.");

        var normalizedOutcome = string.IsNullOrWhiteSpace(dto.Outcome)
            ? ActionOutcomes.Neutral
            : ActionOutcomes.Normalize(dto.Outcome)
              ?? throw new ArgumentException($"Invalid action outcome '{dto.Outcome}'. Allowed: {string.Join(", ", ActionOutcomes.Allowed)}.");

        var normalizedScope = string.IsNullOrWhiteSpace(dto.Scope)
            ? ElectionScopes.National
            : ElectionScopes.Normalize(dto.Scope)
              ?? throw new ArgumentException($"Invalid scope '{dto.Scope}'. Allowed: {string.Join(", ", ElectionScopes.Allowed)}.");

        if (normalizedType == NewsItemTypes.PromiseUpdate && !dto.CandidateProfileId.HasValue)
            throw new ArgumentException("Promise updates must be linked to a candidate.");

        var isPromiseRelevant = dto.IsRelevantToPromise || normalizedType == NewsItemTypes.PromiseUpdate;
        var (basePoints, multiplier, awardedPoints) = normalizedType == NewsItemTypes.LawOrReform
            ? (0, 1, 0)
            : AccountabilityScoring.Calculate(
                normalizedType,
                normalizedOutcome,
                dto.CandidateProfileId,
                isPromiseRelevant);

        var aiSummary = string.IsNullOrWhiteSpace(dto.AiSummary) ? null : dto.AiSummary.Trim();
        var lawDocText = string.IsNullOrWhiteSpace(dto.LawDocumentText) ? null : dto.LawDocumentText.Trim();

        if (normalizedType == NewsItemTypes.LawOrReform
            && string.IsNullOrWhiteSpace(aiSummary)
            && !string.IsNullOrWhiteSpace(lawDocText)
            && lawDocText.Length >= 20
            && _lawSummaryService != null)
        {
            var generated = await _lawSummaryService.SummarizeAsync(new SummarizeLawRequestDto
            {
                Title = dto.Title.Trim(),
                DocumentText = lawDocText
            });
            aiSummary = generated.PlainLanguageSummary;
        }

        var newsId = Guid.NewGuid();
        var attachments = BuildPoliticianAttachments(newsId, dto.PoliticianAttachments);

        var entity = new NewsItem
        {
            Id = newsId,
            Title = dto.Title.Trim(),
            Summary = dto.Summary.Trim(),
            Type = normalizedType,
            Outcome = normalizedOutcome,
            Scope = normalizedScope,
            Country = string.IsNullOrWhiteSpace(dto.Country) ? null : dto.Country.Trim(),
            Region = string.IsNullOrWhiteSpace(dto.Region) ? null : dto.Region.Trim(),
            City = string.IsNullOrWhiteSpace(dto.City) ? null : dto.City.Trim(),
            IsRelevantToPromise = isPromiseRelevant,
            PromiseReference = string.IsNullOrWhiteSpace(dto.PromiseReference) ? null : dto.PromiseReference.Trim(),
            SourceUrl = string.IsNullOrWhiteSpace(dto.SourceUrl) ? null : dto.SourceUrl.Trim(),
            LawDocumentText = lawDocText,
            AiSummary = aiSummary,
            BasePoints = basePoints,
            PromiseMultiplier = multiplier,
            AwardedPoints = awardedPoints,
            CandidateProfileId = dto.CandidateProfileId,
            ElectionId = dto.ElectionId,
            PoliticianAttachments = attachments,
            CreatedByUserId = userId,
            PublishedAt = DateTime.UtcNow
        };

        var saved = await _newsRepository.AddAsync(entity);
        if (_auditService != null)
        {
            await _auditService.RecordAsync(
                "NewsItem.Published",
                nameof(NewsItem),
                saved.Id.ToString(),
                actorUserId: userId,
                details: $"Published {saved.Type} ({saved.Outcome}, {saved.AwardedPoints} pts, {saved.PoliticianAttachments.Count} attachments)");
        }
        return MapToDto(saved);
    }

    public async Task<NewsItemDto> ReactToNewsItemAsync(Guid userId, Guid newsItemId, ReactToNewsItemDto dto)
    {
        var verifierCandidate = await _candidateRepository.GetByUserIdAsync(userId)
            ?? throw new UnauthorizedAccessException("Only registered verified candidates can verify or dispute political actions.");

        var normalizedReaction = ReactionTypes.Normalize(dto.ReactionType)
            ?? throw new ArgumentException($"Invalid reaction type '{dto.ReactionType}'. Allowed: {string.Join(", ", ReactionTypes.Allowed)}.");

        var item = await _newsRepository.GetTrackedByIdAsync(newsItemId)
            ?? throw new KeyNotFoundException("News item not found.");

        if (item.Type == NewsItemTypes.ElectionAnnouncement)
            throw new ArgumentException("Election announcements are informational and do not receive verification points.");

        var isSelfAction = item.CandidateProfileId == verifierCandidate.Id
            || item.PoliticianAttachments.Any(a => a.CandidateProfileId == verifierCandidate.Id);

        if (isSelfAction)
            throw new UnauthorizedAccessException("You cannot verify or dispute your own political action or law.");

        var existing = item.Reactions.FirstOrDefault(r => r.CandidateProfileId == verifierCandidate.Id);

        NewsItem updated;
        if (existing != null && existing.ReactionType.Equals(normalizedReaction, StringComparison.OrdinalIgnoreCase))
        {
            updated = await _newsRepository.SaveReactionAsync(newsItemId, existing, null, removeExisting: true);
        }
        else if (existing != null)
        {
            existing.ReactionType = normalizedReaction;
            existing.CreatedAt = DateTime.UtcNow;
            updated = await _newsRepository.SaveReactionAsync(newsItemId, existing, null, removeExisting: false);
        }
        else
        {
            var reaction = new NewsItemReaction
            {
                Id = Guid.NewGuid(),
                NewsItemId = newsItemId,
                CandidateProfileId = verifierCandidate.Id,
                ReactionType = normalizedReaction,
                CreatedAt = DateTime.UtcNow
            };
            updated = await _newsRepository.SaveReactionAsync(newsItemId, null, reaction, removeExisting: false);
        }

        if (_auditService != null)
        {
            await _auditService.RecordAsync(
                "NewsItem.Reacted",
                nameof(NewsItem),
                newsItemId.ToString(),
                actorUserId: userId,
                details: $"Candidate {verifierCandidate.Id} toggled '{normalizedReaction}' reaction");
        }

        return MapToDto(updated);
    }

    public async Task<IEnumerable<NewsItemDto>> GetNewsAsync(NewsFilterDto? filter = null)
    {
        var items = await _newsRepository.GetAllAsync();

        if (filter != null)
        {
            items = ApplyFilter(items, filter);
        }

        return items.Select(MapToDto);
    }

    public async Task<AccountabilityScoreboardDto> GetScoreboardAsync()
    {
        var candidates = (await _candidateRepository.GetAllAsync()).ToList();
        var parties = (await _partyRepository.GetAllAsync()).ToList();
        var newsItems = (await _newsRepository.GetAllAsync()).ToList();

        var candidateScoreLookup = new Dictionary<Guid, int>();
        var candidateScores = new List<CandidateScoreDto>();

        foreach (var candidate in candidates)
        {
            var (points, actionsCount, promiseCount) = ComputeCandidateMetrics(candidate.Id, newsItems);
            candidateScoreLookup[candidate.Id] = points;

            candidateScores.Add(new CandidateScoreDto
            {
                CandidateId = candidate.Id,
                CandidateName = $"{candidate.FirstName} {candidate.LastName}".Trim(),
                TotalPoints = points,
                ActionsCount = actionsCount,
                PromiseRelevantActionsCount = promiseCount
            });
        }

        // Party score = strictly derived ONLY from its member candidates' scores
        var partyScores = new List<PartyScoreDto>();
        foreach (var party in parties)
        {
            var memberIds = candidates
                .Where(c => c.Parties.Any(p => p.Id == party.Id))
                .Select(c => c.Id)
                .ToList();

            var partyTotal = memberIds.Sum(id => candidateScoreLookup.GetValueOrDefault(id, 0));
            var average = memberIds.Count > 0
                ? Math.Round((double)partyTotal / memberIds.Count, 1)
                : 0.0;

            partyScores.Add(new PartyScoreDto
            {
                PartyId = party.Id,
                PartyName = party.Name,
                MemberCount = memberIds.Count,
                TotalPoints = partyTotal,
                AveragePointsPerMember = average
            });
        }

        return new AccountabilityScoreboardDto
        {
            Candidates = candidateScores
                .OrderByDescending(c => c.TotalPoints)
                .ThenBy(c => c.CandidateName)
                .ToList(),
            Parties = partyScores
                .OrderByDescending(p => p.AveragePointsPerMember)
                .ThenByDescending(p => p.TotalPoints)
                .ThenBy(p => p.PartyName)
                .ToList()
        };
    }

    public static (int TotalPoints, int ActionsCount, int PromiseRelevantCount) ComputeCandidateMetrics(
        Guid candidateId,
        IEnumerable<NewsItem> newsItems)
    {
        var totalPoints = 0;
        var actionsCount = 0;
        var promiseCount = 0;

        foreach (var item in newsItems)
        {
            if (item.Type == NewsItemTypes.ElectionAnnouncement) continue;

            var peerPoints = GetPeerReactionPoints(item);

            if (item.Type == NewsItemTypes.LawOrReform)
            {
                var attachment = item.PoliticianAttachments.FirstOrDefault(a => a.CandidateProfileId == candidateId);
                if (attachment != null)
                {
                    totalPoints += attachment.AwardedPoints + peerPoints;
                    actionsCount++;
                    if (attachment.IsRelevantToPromise) promiseCount++;
                }
            }
            else if (item.CandidateProfileId == candidateId)
            {
                totalPoints += item.AwardedPoints + peerPoints;
                actionsCount++;
                if (item.IsRelevantToPromise) promiseCount++;
            }
        }

        return (totalPoints, actionsCount, promiseCount);
    }

    public static NewsItemDto MapToDto(NewsItem item)
    {
        var supportCount = item.Reactions.Count(r => r.ReactionType == ReactionTypes.Support);
        var disputeCount = item.Reactions.Count(r => r.ReactionType == ReactionTypes.Dispute);
        var peerPoints = item.Type == NewsItemTypes.ElectionAnnouncement
            ? 0
            : AccountabilityScoring.CalculatePeerReactionPoints(supportCount, disputeCount);

        return new NewsItemDto
        {
            Id = item.Id,
            Title = item.Title,
            Summary = item.Summary,
            Type = item.Type,
            Outcome = item.Outcome,
            Scope = item.Scope,
            Country = item.Country,
            Region = item.Region,
            City = item.City,
            IsRelevantToPromise = item.IsRelevantToPromise,
            PromiseReference = item.PromiseReference,
            SourceUrl = item.SourceUrl,
            SourceName = item.SourceName,
            SourceTier = item.SourceTier,
            SourceOwnership = item.SourceOwnership,
            ExternalSourceId = item.ExternalSourceId,
            LawDocumentText = item.LawDocumentText,
            AiSummary = item.AiSummary,
            BasePoints = item.BasePoints,
            PromiseMultiplier = item.PromiseMultiplier,
            AwardedPoints = item.AwardedPoints,
            SupportCount = supportCount,
            DisputeCount = disputeCount,
            PeerVerificationPoints = peerPoints,
            EffectivePoints = item.Type == NewsItemTypes.ElectionAnnouncement
                ? 0
                : item.AwardedPoints + peerPoints,
            CandidateProfileId = item.CandidateProfileId,
            CandidateName = item.CandidateProfile != null
                ? $"{item.CandidateProfile.FirstName} {item.CandidateProfile.LastName}".Trim()
                : null,
            ElectionId = item.ElectionId,
            ElectionTitle = item.Election?.Title,
            PoliticianAttachments = item.PoliticianAttachments
                .Select(a => new NewsItemPoliticianAttachmentDto
                {
                    CandidateProfileId = a.CandidateProfileId,
                    CandidateName = a.CandidateProfile != null
                        ? $"{a.CandidateProfile.FirstName} {a.CandidateProfile.LastName}".Trim()
                        : string.Empty,
                    Role = a.Role,
                    Outcome = a.Outcome,
                    IsRelevantToPromise = a.IsRelevantToPromise,
                    AwardedPoints = a.AwardedPoints
                })
                .ToList(),
            PublishedAt = item.PublishedAt
        };
    }

    private static int GetPeerReactionPoints(NewsItem item)
    {
        var supportCount = item.Reactions.Count(r => r.ReactionType == ReactionTypes.Support);
        var disputeCount = item.Reactions.Count(r => r.ReactionType == ReactionTypes.Dispute);
        return AccountabilityScoring.CalculatePeerReactionPoints(supportCount, disputeCount);
    }

    private static List<NewsItemPoliticianAttachment> BuildPoliticianAttachments(
        Guid newsItemId,
        List<AttachPoliticianToLawDto>? inputs)
    {
        if (inputs == null || inputs.Count == 0) return [];

        var list = new List<NewsItemPoliticianAttachment>();
        foreach (var input in inputs.Where(i => i.CandidateProfileId != Guid.Empty).DistinctBy(i => i.CandidateProfileId))
        {
            var role = LawAttachmentRoles.Normalize(input.Role)
                ?? throw new ArgumentException($"Invalid law role '{input.Role}'. Allowed: {string.Join(", ", LawAttachmentRoles.Allowed)}.");
            var outcome = ActionOutcomes.Normalize(input.Outcome)
                ?? throw new ArgumentException($"Invalid attachment outcome '{input.Outcome}'. Allowed: {string.Join(", ", ActionOutcomes.Allowed)}.");

            var (basePts, mult, awarded) = AccountabilityScoring.CalculateLawAttachment(role, outcome, input.IsRelevantToPromise);
            list.Add(new NewsItemPoliticianAttachment
            {
                Id = Guid.NewGuid(),
                NewsItemId = newsItemId,
                CandidateProfileId = input.CandidateProfileId,
                Role = role,
                Outcome = outcome,
                IsRelevantToPromise = input.IsRelevantToPromise,
                BasePoints = basePts,
                PromiseMultiplier = mult,
                AwardedPoints = awarded
            });
        }

        return list;
    }

    private static IEnumerable<NewsItem> ApplyFilter(IEnumerable<NewsItem> items, NewsFilterDto filter)
    {
        var result = items;

        if (!string.IsNullOrWhiteSpace(filter.Scope))
        {
            var scope = filter.Scope.Trim();
            result = result.Where(n => n.Scope.Equals(scope, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(filter.Country))
        {
            var country = filter.Country.Trim();
            result = result.Where(n => n.Country != null && n.Country.Contains(country, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(filter.Region))
        {
            var region = filter.Region.Trim();
            result = result.Where(n => n.Region != null && n.Region.Contains(region, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(filter.City))
        {
            var city = filter.City.Trim();
            result = result.Where(n => n.City != null && n.City.Contains(city, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(filter.Type))
        {
            var type = filter.Type.Trim();
            result = result.Where(n => n.Type.Equals(type, StringComparison.OrdinalIgnoreCase));
        }

        if (filter.CandidateProfileId.HasValue)
        {
            var candId = filter.CandidateProfileId.Value;
            result = result.Where(n =>
                n.CandidateProfileId == candId ||
                n.PoliticianAttachments.Any(a => a.CandidateProfileId == candId));
        }

        if (filter.ElectionId.HasValue)
        {
            var electionId = filter.ElectionId.Value;
            result = result.Where(n => n.ElectionId == electionId);
        }

        if (filter.PromiseRelevantOnly == true)
        {
            result = result.Where(n =>
                n.IsRelevantToPromise ||
                n.PoliticianAttachments.Any(a => a.IsRelevantToPromise));
        }

        return result;
    }
}

using Backend.Core.DTOs;
using Backend.Core.Interfaces;
using Backend.Core.Models;

namespace Backend.Core.Services;

public class NewsService : INewsService
{
    private readonly INewsRepository _newsRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IPartyRepository _partyRepository;

    public NewsService(
        INewsRepository newsRepository,
        ICandidateRepository candidateRepository,
        IPartyRepository partyRepository)
    {
        _newsRepository = newsRepository;
        _candidateRepository = candidateRepository;
        _partyRepository = partyRepository;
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
        var (basePoints, multiplier, awardedPoints) = AccountabilityScoring.Calculate(
            normalizedType,
            normalizedOutcome,
            dto.CandidateProfileId,
            isPromiseRelevant);

        var entity = new NewsItem
        {
            Id = Guid.NewGuid(),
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
            BasePoints = basePoints,
            PromiseMultiplier = multiplier,
            AwardedPoints = awardedPoints,
            CandidateProfileId = dto.CandidateProfileId,
            ElectionId = dto.ElectionId,
            CreatedByUserId = userId,
            PublishedAt = DateTime.UtcNow
        };

        var saved = await _newsRepository.AddAsync(entity);
        return MapToDto(saved);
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

        // Candidate score = strict sum of awarded points from linked political actions / promise updates
        var actionsByCandidate = newsItems
            .Where(n => n.CandidateProfileId.HasValue && n.Type != NewsItemTypes.ElectionAnnouncement)
            .GroupBy(n => n.CandidateProfileId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        var candidateScoreLookup = new Dictionary<Guid, int>();
        var candidateScores = new List<CandidateScoreDto>();

        foreach (var candidate in candidates)
        {
            actionsByCandidate.TryGetValue(candidate.Id, out var actions);
            var totalPoints = actions?.Sum(a => a.AwardedPoints) ?? 0;
            candidateScoreLookup[candidate.Id] = totalPoints;

            candidateScores.Add(new CandidateScoreDto
            {
                CandidateId = candidate.Id,
                CandidateName = $"{candidate.FirstName} {candidate.LastName}".Trim(),
                TotalPoints = totalPoints,
                ActionsCount = actions?.Count ?? 0,
                PromiseRelevantActionsCount = actions?.Count(a => a.IsRelevantToPromise) ?? 0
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

    public static NewsItemDto MapToDto(NewsItem item)
    {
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
            BasePoints = item.BasePoints,
            PromiseMultiplier = item.PromiseMultiplier,
            AwardedPoints = item.AwardedPoints,
            CandidateProfileId = item.CandidateProfileId,
            CandidateName = item.CandidateProfile != null
                ? $"{item.CandidateProfile.FirstName} {item.CandidateProfile.LastName}".Trim()
                : null,
            ElectionId = item.ElectionId,
            ElectionTitle = item.Election?.Title,
            PublishedAt = item.PublishedAt
        };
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
            result = result.Where(n => n.CandidateProfileId == candId);
        }

        if (filter.ElectionId.HasValue)
        {
            var electionId = filter.ElectionId.Value;
            result = result.Where(n => n.ElectionId == electionId);
        }

        if (filter.PromiseRelevantOnly == true)
        {
            result = result.Where(n => n.IsRelevantToPromise);
        }

        return result;
    }
}

namespace Backend.Core.Models;

public static class NewsItemTypes
{
    public const string ElectionAnnouncement = "ElectionAnnouncement";
    public const string PoliticalAction = "PoliticalAction";
    public const string PromiseUpdate = "PromiseUpdate";
    public const string LawOrReform = "LawOrReform";

    public static readonly IReadOnlyList<string> Allowed =
    [
        ElectionAnnouncement,
        PoliticalAction,
        PromiseUpdate,
        LawOrReform
    ];

    public static string? Normalize(string? type)
    {
        if (string.IsNullOrWhiteSpace(type)) return null;
        return Allowed.FirstOrDefault(t => t.Equals(type.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}

public static class ActionOutcomes
{
    public const string Positive = "Positive";
    public const string Neutral = "Neutral";
    public const string Negative = "Negative";

    public static readonly IReadOnlyList<string> Allowed =
    [
        Positive,
        Neutral,
        Negative
    ];

    public static string? Normalize(string? outcome)
    {
        if (string.IsNullOrWhiteSpace(outcome)) return null;
        return Allowed.FirstOrDefault(o => o.Equals(outcome.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}

public static class LawAttachmentRoles
{
    public const string Sponsored = "Sponsored";
    public const string VotedFor = "VotedFor";
    public const string VotedAgainst = "VotedAgainst";
    public const string Abstained = "Abstained";

    public static readonly IReadOnlyList<string> Allowed =
    [
        Sponsored,
        VotedFor,
        VotedAgainst,
        Abstained
    ];

    public static string? Normalize(string? role)
    {
        if (string.IsNullOrWhiteSpace(role)) return null;
        return Allowed.FirstOrDefault(r => r.Equals(role.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}

public static class SourceTiers
{
    public const string Tier1Official = "Tier1Official";
    public const string Tier2AccreditedMedia = "Tier2AccreditedMedia";

    public static readonly IReadOnlyList<string> Allowed =
    [
        Tier1Official,
        Tier2AccreditedMedia
    ];

    public static string? Normalize(string? tier)
    {
        if (string.IsNullOrWhiteSpace(tier)) return null;
        return Allowed.FirstOrDefault(t => t.Equals(tier.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}

public static class ReactionTypes
{
    public const string Support = "Support";
    public const string Dispute = "Dispute";

    public static readonly IReadOnlyList<string> Allowed =
    [
        Support,
        Dispute
    ];

    public static string? Normalize(string? reaction)
    {
        if (string.IsNullOrWhiteSpace(reaction)) return null;
        return Allowed.FirstOrDefault(r => r.Equals(reaction.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>
/// Pure, deterministic accountability scoring policy (SRP / OCP).
/// - General announcements award 0 points (prevents media hype from distorting scores).
/// - Concrete political actions award base points when linked to a candidate.
/// - Laws/Reforms award role-weighted points to each attached politician.
/// - Actions relevant to election promises receive a 2x multiplier.
/// - Verified candidate peer reactions (Support/Dispute) add a bounded bonus clamped to [-5, +5].
/// </summary>
public static class AccountabilityScoring
{
    public const int StandardActionBasePoints = 5;
    public const int PromiseUpdateBasePoints = 6;
    public const int LawSponsorBasePoints = 8;
    public const int LawVoteBasePoints = 5;
    public const int PromiseRelevanceMultiplier = 2;
    public const int MaxPeerReactionImpact = 5;

    public static (int BasePoints, int Multiplier, int AwardedPoints) Calculate(
        string type,
        string outcome,
        Guid? candidateProfileId,
        bool isRelevantToPromise)
    {
        if (type == NewsItemTypes.ElectionAnnouncement || !candidateProfileId.HasValue)
        {
            return (0, 1, 0);
        }

        if (outcome == ActionOutcomes.Neutral)
        {
            return (0, 1, 0);
        }

        var magnitude = type == NewsItemTypes.PromiseUpdate
            ? PromiseUpdateBasePoints
            : StandardActionBasePoints;

        var signedBase = outcome == ActionOutcomes.Negative ? -magnitude : magnitude;
        var multiplier = isRelevantToPromise || type == NewsItemTypes.PromiseUpdate
            ? PromiseRelevanceMultiplier
            : 1;

        return (signedBase, multiplier, signedBase * multiplier);
    }

    public static (int BasePoints, int Multiplier, int AwardedPoints) CalculateLawAttachment(
        string role,
        string outcome,
        bool isRelevantToPromise)
    {
        if (role == LawAttachmentRoles.Abstained || outcome == ActionOutcomes.Neutral)
        {
            return (0, 1, 0);
        }

        var magnitude = role == LawAttachmentRoles.Sponsored
            ? LawSponsorBasePoints
            : LawVoteBasePoints;

        var signedBase = outcome == ActionOutcomes.Negative ? -magnitude : magnitude;
        var multiplier = isRelevantToPromise ? PromiseRelevanceMultiplier : 1;

        return (signedBase, multiplier, signedBase * multiplier);
    }

    public static int CalculatePeerReactionPoints(int supportCount, int disputeCount)
    {
        return Math.Clamp(supportCount - disputeCount, -MaxPeerReactionImpact, MaxPeerReactionImpact);
    }
}

namespace Backend.Core.Models;

public static class NewsItemTypes
{
    public const string ElectionAnnouncement = "ElectionAnnouncement";
    public const string PoliticalAction = "PoliticalAction";
    public const string PromiseUpdate = "PromiseUpdate";

    public static readonly IReadOnlyList<string> Allowed =
    [
        ElectionAnnouncement,
        PoliticalAction,
        PromiseUpdate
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

/// <summary>
/// Pure, deterministic accountability scoring policy (SRP / OCP).
/// - General announcements award 0 points (prevents media hype from distorting scores).
/// - Concrete political actions award base points when linked to a candidate.
/// - Actions directly relevant to election promises receive a 2x multiplier.
/// </summary>
public static class AccountabilityScoring
{
    public const int StandardActionBasePoints = 5;
    public const int PromiseUpdateBasePoints = 6;
    public const int PromiseRelevanceMultiplier = 2;

    public static (int BasePoints, int Multiplier, int AwardedPoints) Calculate(
        string type,
        string outcome,
        Guid? candidateProfileId,
        bool isRelevantToPromise)
    {
        // Announcements and unlinked general news never award points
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
}

namespace Backend.Core.Models;

public static class ElectionScopes
{
    public const string Municipal = "Municipal";
    public const string Regional = "Regional";
    public const string National = "National";
    public const string Supranational = "Supranational";
    public const string Custom = "Custom";

    public static readonly IReadOnlyList<string> Allowed =
    [
        Municipal,
        Regional,
        National,
        Supranational,
        Custom
    ];

    public static string? Normalize(string? scope)
    {
        if (string.IsNullOrWhiteSpace(scope)) return null;
        return Allowed.FirstOrDefault(s => s.Equals(scope.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}

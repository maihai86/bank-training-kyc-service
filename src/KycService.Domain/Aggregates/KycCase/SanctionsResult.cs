using KycService.Domain.ValueObjects;

namespace KycService.Domain.Aggregates.KycCase;

public sealed record SanctionsResult
{
    public bool IsMatch { get; }
    public string? MatchedList { get; }
    public string? MatchedName { get; }
    public decimal MatchScore { get; }
    public DateTimeOffset ScreenedAt { get; }

    private SanctionsResult(bool isMatch, string? matchedList, string? matchedName, decimal matchScore)
    {
        IsMatch = isMatch;
        MatchedList = matchedList;
        MatchedName = matchedName;
        MatchScore = matchScore;
        ScreenedAt = DateTimeOffset.UtcNow;
    }

    public static SanctionsResult Match(SanctionsList list, string matchedName, decimal score) =>
        new(true, list.ToString(), matchedName, score);

    public static SanctionsResult Clear() =>
        new(false, null, null, 0);
}

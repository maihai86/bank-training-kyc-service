using KycService.Domain.ValueObjects;

namespace KycService.Application.Common.Interfaces;

public sealed record SanctionsScreeningResult(
    bool IsMatch,
    SanctionsList List,
    string? MatchedName,
    decimal Score);

public interface ISanctionsProvider
{
    Task<SanctionsScreeningResult> ScreenAsync(
        SanctionsList list,
        string fullName,
        DateOnly dateOfBirth,
        CancellationToken cancellationToken = default);
}

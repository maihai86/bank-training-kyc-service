using KycService.Application.Common.Interfaces;
using KycService.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace KycService.Infrastructure.ExternalServices;

/// <summary>
/// UN Security Council Consolidated List screening provider.
/// </summary>
public sealed class UnSanctionsProvider(ILogger<UnSanctionsProvider> logger) : ISanctionsProvider
{
    public async Task<SanctionsScreeningResult> ScreenAsync(
        SanctionsList list,
        string fullName,
        DateOnly dateOfBirth,
        CancellationToken cancellationToken = default)
    {
        if (list != SanctionsList.Un)
            throw new ArgumentException($"This provider only handles UN list, got: {list}");

        logger.LogInformation("Screening against UN | Name: {Name}", fullName);

        // TODO: Integrate with UN Consolidated List XML feed or sanctions vendor
        await Task.Delay(10, cancellationToken); // Simulate async I/O

        // Stub: no match
        return new SanctionsScreeningResult(false, SanctionsList.Un, null, 0);
    }
}

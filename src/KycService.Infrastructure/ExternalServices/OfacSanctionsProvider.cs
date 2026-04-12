using KycService.Application.Common.Interfaces;
using KycService.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace KycService.Infrastructure.ExternalServices;

/// <summary>
/// OFAC Specially Designated Nationals (SDN) list screening provider.
/// In production, this calls the OFAC SDN API or a sanctions screening vendor.
/// </summary>
public sealed class OfacSanctionsProvider(ILogger<OfacSanctionsProvider> logger) : ISanctionsProvider
{
    public async Task<SanctionsScreeningResult> ScreenAsync(
        SanctionsList list,
        string fullName,
        DateOnly dateOfBirth,
        CancellationToken cancellationToken = default)
    {
        if (list != SanctionsList.Ofac)
            throw new ArgumentException($"This provider only handles OFAC list, got: {list}");

        logger.LogInformation("Screening against OFAC | Name: {Name}", fullName);

        // TODO: Integrate with real OFAC SDN API or vendor (e.g., ComplyAdvantage, Refinitiv WorldCheck)
        await Task.Delay(10, cancellationToken); // Simulate async I/O

        // Stub: no match
        return new SanctionsScreeningResult(false, SanctionsList.Ofac, null, 0);
    }
}

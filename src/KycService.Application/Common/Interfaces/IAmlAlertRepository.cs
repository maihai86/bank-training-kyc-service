using KycService.Domain.Aggregates.AmlAlert;

namespace KycService.Application.Common.Interfaces;

public interface IAmlAlertRepository
{
    Task<AmlAlert?> GetByIdAsync(AmlAlertId id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AmlAlert>> GetByKycCaseIdAsync(Guid kycCaseId, CancellationToken cancellationToken = default);
    Task AddAsync(AmlAlert alert, CancellationToken cancellationToken = default);
    Task UpdateAsync(AmlAlert alert, CancellationToken cancellationToken = default);
}

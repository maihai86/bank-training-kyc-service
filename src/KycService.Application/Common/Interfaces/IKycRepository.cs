using KycService.Domain.Aggregates.KycCase;

namespace KycService.Application.Common.Interfaces;

public interface IKycRepository
{
    Task<KycCase?> GetByIdAsync(KycCaseId id, CancellationToken cancellationToken = default);
    Task<KycCase?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(KycCase kycCase, CancellationToken cancellationToken = default);
    Task UpdateAsync(KycCase kycCase, CancellationToken cancellationToken = default);
}

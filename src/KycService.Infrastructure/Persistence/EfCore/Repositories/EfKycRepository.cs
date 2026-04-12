using KycService.Application.Common.Interfaces;
using KycService.Domain.Aggregates.KycCase;
using Microsoft.EntityFrameworkCore;

namespace KycService.Infrastructure.Persistence.EfCore.Repositories;

public sealed class EfKycRepository(KycDbContext dbContext) : IKycRepository
{
    public async Task<KycCase?> GetByIdAsync(KycCaseId id, CancellationToken cancellationToken = default) =>
        await dbContext.KycCases
            .Include(x => x.Documents)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<KycCase?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.KycCases
            .Include(x => x.Documents)
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

    public async Task AddAsync(KycCase kycCase, CancellationToken cancellationToken = default) =>
        await dbContext.KycCases.AddAsync(kycCase, cancellationToken);

    public Task UpdateAsync(KycCase kycCase, CancellationToken cancellationToken = default)
    {
        dbContext.KycCases.Update(kycCase);
        return Task.CompletedTask;
    }
}

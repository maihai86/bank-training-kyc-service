using KycService.Application.Common.Interfaces;
using KycService.Domain.Aggregates.AmlAlert;
using Microsoft.EntityFrameworkCore;

namespace KycService.Infrastructure.Persistence.EfCore.Repositories;

public sealed class EfAmlAlertRepository(KycDbContext dbContext) : IAmlAlertRepository
{
    public async Task<AmlAlert?> GetByIdAsync(AmlAlertId id, CancellationToken cancellationToken = default) =>
        await dbContext.AmlAlerts.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<AmlAlert>> GetByKycCaseIdAsync(
        Guid kycCaseId,
        CancellationToken cancellationToken = default) =>
        await dbContext.AmlAlerts
            .Where(x => x.KycCaseId == kycCaseId)
            .OrderByDescending(x => x.RaisedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(AmlAlert alert, CancellationToken cancellationToken = default) =>
        await dbContext.AmlAlerts.AddAsync(alert, cancellationToken);

    public Task UpdateAsync(AmlAlert alert, CancellationToken cancellationToken = default)
    {
        dbContext.AmlAlerts.Update(alert);
        return Task.CompletedTask;
    }
}

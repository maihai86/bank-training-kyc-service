using KycService.Application.Common.Interfaces;

namespace KycService.Infrastructure.Persistence.EfCore;

public sealed class UnitOfWork(KycDbContext dbContext) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}

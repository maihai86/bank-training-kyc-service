using KycService.Domain.Aggregates.AmlAlert;
using KycService.Domain.Aggregates.KycCase;
using Microsoft.EntityFrameworkCore;

namespace KycService.Infrastructure.Persistence.EfCore;

public sealed class KycDbContext(DbContextOptions<KycDbContext> options) : DbContext(options)
{
    public DbSet<Domain.Aggregates.KycCase.KycCase> KycCases => Set<Domain.Aggregates.KycCase.KycCase>();
    public DbSet<AmlAlert> AmlAlerts => Set<AmlAlert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(KycDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}

using Microsoft.EntityFrameworkCore;

namespace Logili.Infrastructure.Reporting;

internal sealed class ReportingDbContext(DbContextOptions<ReportingDbContext> options)
    : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("reporting");
    }
}

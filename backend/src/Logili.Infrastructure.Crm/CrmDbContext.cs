using Microsoft.EntityFrameworkCore;

namespace Logili.Infrastructure.Crm;

internal sealed class CrmDbContext(DbContextOptions<CrmDbContext> options)
    : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("crm");
    }
}

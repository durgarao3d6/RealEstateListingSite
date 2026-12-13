using Microsoft.EntityFrameworkCore;

namespace Logili.Infrastructure.Tracking;

internal sealed class TrackingDbContext(DbContextOptions<TrackingDbContext> options)
    : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("tracking");
    }
}

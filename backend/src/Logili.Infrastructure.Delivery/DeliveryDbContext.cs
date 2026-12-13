using Microsoft.EntityFrameworkCore;

namespace Logili.Infrastructure.Delivery;

internal sealed class DeliveryDbContext(DbContextOptions<DeliveryDbContext> options)
    : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("delivery");
    }
}

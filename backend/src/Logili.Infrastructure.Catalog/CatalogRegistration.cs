using Microsoft.EntityFrameworkCore;
using Logili.Application.Catalog;
using Microsoft.Extensions.DependencyInjection;

namespace Logili.Infrastructure.Catalog;
public static class CatalogRegistration
{
    public static IServiceCollection AddCatalog(this IServiceCollection services, string? connection)
    {
        services.AddDbContext<CatalogDbContext>(o => o.UseSqlServer(connection));
        services.AddScoped<IHomeReader, SqlHomeReader>();
        return services.AddScoped<SearchHomesHandler>();
    }
}

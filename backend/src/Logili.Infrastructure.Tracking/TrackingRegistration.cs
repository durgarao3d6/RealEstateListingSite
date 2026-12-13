using Microsoft.EntityFrameworkCore;
using Logili.Application.Tracking;
using Microsoft.Extensions.DependencyInjection;

namespace Logili.Infrastructure.Tracking;
public static class TrackingRegistration
{
    public static void AddActivity(this IServiceCollection services, string? connection)
    {
        services.AddDbContext<TrackingDbContext>(o => o.UseSqlServer(connection));
        services.AddScoped<IActivityStore, ActivityStore>();
        services.AddScoped<ActivityHandler>();
    }
}

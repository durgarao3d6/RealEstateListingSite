using Logili.Application.Staff;
using Microsoft.EntityFrameworkCore;
using Logili.Application.Enquiries;
using Microsoft.Extensions.DependencyInjection;

namespace Logili.Infrastructure.Crm;
public static class CrmRegistration
{
    public static void AddEnquiries(this IServiceCollection services, string? connection, string? bridgeKey)
    {
        services.AddDbContext<CrmDbContext>(o => o.UseSqlServer(connection));
        services.AddScoped<IEnquiryStore, EnquiryStore>();
        services.AddScoped<SubmitHandler>();
        services.AddScoped<IInbox, Inbox>();
        services.AddSingleton<IJourneys>(new TrackingBridge(bridgeKey));
        services.AddScoped<DeskHandler>();
    }
}

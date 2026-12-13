using Microsoft.EntityFrameworkCore;
using Logili.Application.Enquiries;
using Microsoft.Extensions.DependencyInjection;

namespace Logili.Infrastructure.Crm;
public static class CrmRegistration
{
    public static void AddEnquiries(this IServiceCollection services, string? connection)
    {
        services.AddDbContext<CrmDbContext>(o => o.UseSqlServer(connection));
        services.AddScoped<IEnquiryStore, EnquiryStore>();
        services.AddScoped<SubmitHandler>();
    }
}

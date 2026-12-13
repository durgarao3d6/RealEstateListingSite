using Logili.Infrastructure.Crm;
using Microsoft.AspNetCore.RateLimiting;
using Logili.Infrastructure.Catalog;
using Logili.Presentation.Configuration;

namespace Logili.Api;

public partial class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddLogiliHttp();
        builder.Services.AddDataProtection();
        builder.Services.AddEnquiries(builder.Configuration.GetConnectionString("Core"));
        builder.Services.AddRateLimiter(o => o.AddFixedWindowLimiter("forms", p => { p.PermitLimit = 60; p.Window = TimeSpan.FromMinutes(1); }));
        builder.Services.AddCatalog(builder.Configuration.GetConnectionString("Core"));

        var app = builder.Build();
        app.UseRouting();
        app.UseRateLimiter();
        app.UseLogiliHttp();
        app.Run();
    }
}

using Logili.Infrastructure.Tracking;
using Microsoft.AspNetCore.RateLimiting;
using Logili.Presentation.Configuration;

namespace Logili.Tracking.Api;

public partial class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddLogiliHttp();
        builder.Services.AddDataProtection();
        builder.Services.AddActivity(builder.Configuration.GetConnectionString("Tracking"));
        builder.Services.AddRateLimiter(o => o.AddFixedWindowLimiter("events", p => { p.PermitLimit = 240; p.Window = TimeSpan.FromMinutes(1); }));

        var app = builder.Build();
        app.UseRouting();
        app.UseRateLimiter();
        app.UseLogiliHttp();
        app.Run();
    }
}

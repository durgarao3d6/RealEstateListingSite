using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Logili.Presentation.Configuration;

public static class HttpConfiguration
{
    public static IServiceCollection AddLogiliHttp(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddControllers();
        return services;
    }

    public static WebApplication UseLogiliHttp(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.MapControllers();
        return app;
    }
}

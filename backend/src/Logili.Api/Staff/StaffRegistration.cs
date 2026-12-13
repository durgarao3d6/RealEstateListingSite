using Microsoft.AspNetCore.Authentication.Cookies;

namespace Logili.Api.Staff;
public static class StaffRegistration
{
    public static void AddLocalStaff(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.AddSingleton<LocalAccess>();
        services.AddAntiforgery(o =>
        {
            o.HeaderName = "X-CSRF";
            o.Cookie.Path = "/staff-api";
            o.Cookie.Name = "lg_csrf";
            o.Cookie.SameSite = SameSiteMode.Strict;
        });
        services.AddAuthentication("Staff").AddCookie("Staff", o =>
        {
            o.Cookie.Name = "lg_staff";
            o.Cookie.HttpOnly = true;
            o.Cookie.SameSite = SameSiteMode.Strict;
            o.Cookie.Path = "/staff-api";
            o.SlidingExpiration = false;
            o.ExpireTimeSpan = LocalAccess.Lifetime;
            o.Events.OnValidatePrincipal = c =>
            {
                if (!c.HttpContext.RequestServices.GetRequiredService<LocalAccess>().Valid(c.Principal))
                    c.RejectPrincipal();
                return Task.CompletedTask;
            };
            o.Events.OnRedirectToLogin = c =>
            {
                c.Response.StatusCode = 401;
                return Task.CompletedTask;
            };
        });
        services.AddAuthorization();
    }
}

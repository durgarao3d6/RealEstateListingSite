using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;

namespace Logili.Api.Staff;
public sealed class LocalAccess(IWebHostEnvironment environment, IConfiguration config, IMemoryCache sessions)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);
    private string? Secret => environment.IsDevelopment() && config["StaffPassword"] is { Length: >= 16 } password ? password : null;

    public bool Valid(ClaimsPrincipal? identity) => Secret != null && identity?.FindFirstValue("sid")is string id && sessions.TryGetValue(id, out _);
    public async Task<bool> Login(HttpContext context, string input)
    {
        if (Secret is not string password || !CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(input)), SHA256.HashData(Encoding.UTF8.GetBytes(password))))
            return false;
        var sid = Guid.NewGuid().ToString();
        sessions.Set(sid, true, Lifetime);
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "Local operator"), new Claim("sid", sid)], "Staff");
        await context.SignInAsync("Staff", new ClaimsPrincipal(identity));
        return true;
    }

    public Task Logout(HttpContext context)
    {
        if (context.User.FindFirstValue("sid")is string sid)
            sessions.Remove(sid);
        return context.SignOutAsync("Staff");
    }
}

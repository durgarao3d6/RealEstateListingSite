using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Logili.IntegrationTests;

public sealed class StaffExpiryTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task ExpiredSessionCannotReadOrChangeAnEnquiry()
    {
        var clock = new Clock();
        var password = Guid.NewGuid().ToString();
        await using var host = new WebApplicationFactory<Api.Program>().WithWebHostBuilder(b =>
            b.UseEnvironment("Development").UseSetting("StaffPassword", password)
                .ConfigureServices(s => s.PostConfigure<CookieAuthenticationOptions>("Staff", o => o.TimeProvider = clock)));
        using var client = host.CreateClient();
        var token = await client.GetFromJsonAsync<JsonElement>("/staff-api/session");
        client.DefaultRequestHeaders.Add("X-CSRF", token.GetProperty("token").GetString());
        Assert.True((await client.PostAsJsonAsync("/staff-api/login", new { password })).IsSuccessStatusCode);
        var signed = await client.GetFromJsonAsync<JsonElement>("/staff-api/session");
        Assert.True(signed.GetProperty("signedIn").GetBoolean());
        client.DefaultRequestHeaders.Remove("X-CSRF");
        var url = "/staff-api/inbox/" + Guid.NewGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync(url, new { stage = "Closed" })).StatusCode);
        clock.Now = clock.Now.AddMinutes(31);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/staff-api/inbox")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsJsonAsync(url, new { stage = "Closed" })).StatusCode);
    }
}

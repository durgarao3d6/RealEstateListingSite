using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Logili.IntegrationTests;
public sealed class AccessTests
{
    [Theory]
    [InlineData("Development", true, true)]
    [InlineData("Production", true, false)]
    [InlineData("Development", false, false)]
    public async Task OnlyConfiguredDevelopmentAcceptsLogin(string environment, bool configure, bool permit)
    {
        var password = Guid.NewGuid().ToString();
        await using var factory = new WebApplicationFactory<Api.Program>().WithWebHostBuilder(b => b.UseEnvironment(environment).UseSetting("StaffPassword", configure ? password : ""));
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/staff-api/inbox")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/staff-api/sessions")).StatusCode);
        async Task<bool> Refresh()
        {
            var response = await client.GetFromJsonAsync<JsonElement>("/staff-api/session");
            client.DefaultRequestHeaders.Remove("X-CSRF");
            client.DefaultRequestHeaders.Add("X-CSRF", response.GetProperty("token").GetString());
            return response.GetProperty("signedIn").GetBoolean();
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/staff-api/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/staff-api/login", new { password })).StatusCode);
        Assert.False(await Refresh());
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/staff-api/login", new { password = "wrong" })).StatusCode);
        Assert.Equal(permit, (await client.PostAsJsonAsync("/staff-api/login", new { password })).IsSuccessStatusCode);
        Assert.Equal(permit, await Refresh());
        if (!permit)
            return;
        Assert.True((await client.PostAsync("/staff-api/logout", null)).IsSuccessStatusCode);
        Assert.False(await Refresh());
    }
}

using System.Net;
using System.Net.Http.Json;
using Logili.Contracts.Operations;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Logili.IntegrationTests;

public sealed class HostTests
{
    [Fact]
    public Task MarketplaceStarts() => CheckHost<Api.Program>("Logili.Api");

    [Fact]
    public Task TrackingStarts() => CheckHost<Tracking.Api.Program>("Logili.Tracking.Api");

    private static async Task CheckHost<T>(string name) where T : class
    {
        await using var factory = new WebApplicationFactory<T>();
        using var client = factory.CreateClient();
        var result = await client.GetFromJsonAsync<LivenessResponse>("/health");
        Assert.Equal(new LivenessResponse(name, "alive"), result);
        using var missing = await client.GetAsync("/absent");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("application/problem+json", missing.Content.Headers.ContentType?.MediaType);
    }
}

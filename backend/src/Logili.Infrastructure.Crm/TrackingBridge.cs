using Logili.Application.Staff;
using System.Net.Http.Json;

namespace Logili.Infrastructure.Crm;
internal sealed class TrackingBridge(string? key) : IJourneys
{
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false, UseProxy = false })
    {
        BaseAddress = new Uri("http://127.0.0.1:5101/"),
        Timeout = TimeSpan.FromSeconds(2)
    };
    public async Task<Journey[]?> Read(Guid? id, string? reference, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(key))
            return null;
        using var req = new HttpRequestMessage(HttpMethod.Get, "internal/sessions" + (id.HasValue ? "?session=" + id : ""));
        req.Headers.Add("X-Bridge", key);
        if (reference != null)
            req.Headers.Add("X-Session", reference);
        try
        {
            using var response = await Client.SendAsync(req, ct);
            if (!response.IsSuccessStatusCode)
                return null;
            return await response.Content.ReadFromJsonAsync<Journey[]>(ct);
        }
        catch (Exception e)when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            return null;
        }
    }
}

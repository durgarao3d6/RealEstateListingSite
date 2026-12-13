using System.Text.Json;
using System.Security.Cryptography;

namespace Logili.Application.Enquiries;
public sealed class SubmitHandler(IEnquiryStore store)
{
    public async Task<Guid?> Submit(Enquiry request)
    {
        var hash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request)));
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        return await store.Save(request, hash, deadline.Token);
    }
}

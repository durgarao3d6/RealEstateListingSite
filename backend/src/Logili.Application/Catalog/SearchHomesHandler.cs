using Logili.Domain.Catalog;

namespace Logili.Application.Catalog;
public sealed class SearchHomesHandler(IHomeReader reader)
{
    public const int PageSize = 6;
    public Task<List<Home>> Search(string? city, string? locality, string? kind, int? beds, long? max, int page, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(page);
        var query = new SearchHomesQuery(city, locality, kind, beds, max.HasValue ? InrAmount.FromRupees(max.Value).Paise : null, page);
        return reader.Search(query, ct);
    }

    public Task<Home?> Find(int id, CancellationToken ct) => reader.Find(id, ct);
}

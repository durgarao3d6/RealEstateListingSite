namespace Logili.Application.Catalog;
public interface IHomeReader
{
    Task<List<Home>> Search(SearchHomesQuery query, CancellationToken ct);
    Task<Home?> Find(int id, CancellationToken ct);
}

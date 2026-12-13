namespace Logili.Contracts.Catalog;
public sealed record SearchResponse(IEnumerable<HomeResponse> Homes, bool HasMore);

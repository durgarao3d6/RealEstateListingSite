namespace Logili.Application.Catalog;
public sealed record SearchHomesQuery(string? City, string? Locality, string? Kind, int? Beds, long? MaxPaise, int Page);

namespace Logili.Contracts.Catalog;
public sealed record HomeResponse(int Id, string Title, string City, string Locality, string Kind, int Beds, int Sqft, decimal Price, int Photo);

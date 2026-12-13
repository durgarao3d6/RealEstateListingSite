namespace Logili.Contracts.Tracking;
public sealed record EventRequest(Guid EventId, string Kind, int? HomeId, int Seconds, string? City, string? Locality, string? Type, int? Beds, long? Max);

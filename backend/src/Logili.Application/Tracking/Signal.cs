namespace Logili.Application.Tracking;
public sealed record Signal(Guid EventId, string Kind, int? HomeId, int Seconds, string Detail);

namespace Logili.Application.Staff;
public sealed record Tick(string Kind, int? HomeId, string Detail, int Seconds, DateTime Seen);

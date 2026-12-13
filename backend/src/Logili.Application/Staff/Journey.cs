namespace Logili.Application.Staff;
public sealed record Journey(Guid Id, DateTime Started, DateTime LastSeen, bool ReturningBrowser, int Seconds, Tick[] Events);

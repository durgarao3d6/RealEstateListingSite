namespace Logili.Application.Tracking;
public sealed class ActivityHandler(IActivityStore store)
{
    public Task<Guid> Allow() => store.Allow();
    public Task Withdraw(Guid grant) => store.Withdraw(grant);
    public Task<string?> Share(Guid grant) => store.Reference(grant);
    public Task<string> Read(Guid? session, string? reference, CancellationToken ct) => store.Read(session, reference, ct);
    public Task<bool> Record(Guid grant, Signal s)
    {
        if (s.EventId == Guid.Empty || s.HomeId is <= 0 || s.Kind is not ("home" or "search" or "view" or "form" or "active") || (s.Kind is "view" or "form" && s.HomeId is null) || s.Seconds is < 0 or > 60 || (s.Kind != "active" && s.Seconds != 0))
            return Task.FromResult(false);
        return store.Record(grant, s);
    }
}

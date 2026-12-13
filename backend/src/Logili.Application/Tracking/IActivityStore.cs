namespace Logili.Application.Tracking;
public interface IActivityStore
{
    Task<Guid> Allow();
    Task Withdraw(Guid grant);
    Task<bool> Record(Guid grant, Signal signal);
    Task<string?> Reference(Guid grant);
    Task<string> Read(Guid? session, string? reference, CancellationToken ct);
}

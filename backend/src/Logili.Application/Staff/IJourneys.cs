namespace Logili.Application.Staff;
public interface IJourneys
{
    Task<Journey[]?> Read(Guid? id, string? reference, CancellationToken ct);
}

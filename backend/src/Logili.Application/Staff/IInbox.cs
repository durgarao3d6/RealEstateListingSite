namespace Logili.Application.Staff;
public interface IInbox
{
    Task<List<InboxRow>> Read(int page, CancellationToken ct);
    Task<int> Count(CancellationToken ct);
    Task<bool> Update(Guid id, string stage, string note, CancellationToken ct);
}

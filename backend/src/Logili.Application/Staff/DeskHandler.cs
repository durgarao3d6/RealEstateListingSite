using Logili.Domain.Enquiries;

namespace Logili.Application.Staff;
public sealed class DeskHandler(IInbox inbox, IJourneys journeys)
{
    public const int Size = 20;
    public Task<Journey[]?> Sessions(Guid? id, CancellationToken ct) => journeys.Read(id, null, ct);
    public Task<int> Count(CancellationToken ct) => inbox.Count(ct);
    public async Task<CaseSummary[]> Cases(int page, CancellationToken ct)
    {
        var rows = await inbox.Read(page, ct);
        return await Task.WhenAll(rows.Select(async row =>
        {
            var journey = row.ShareRef is null ? null : (await journeys.Read(null, row.ShareRef, ct))?.SingleOrDefault();
            var events = journey?.Events.Where(e => e.HomeId == row.HomeId);
            var priority = Interest.Assess(events?.Count(e => e.Kind == "view"), events?.Sum(e => e.Seconds) ?? 0);
            return new CaseSummary(row.Id, row.Buyer, row.Contact, row.Permission, row.HomeId, row.Title, row.City, row.Locality, row.Created, row.Stage, row.Note, priority.Grade, priority.Reason, journey);
        }));
    }

    public async Task<bool> Update(Guid id, string stage, string note)
    {
        if (stage is not ("New" or "Reviewing" or "Closed") || note.Length > 1000)
            return false;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        return await inbox.Update(id, stage, note, timeout.Token);
    }
}

using Microsoft.EntityFrameworkCore;
using Logili.Application.Staff;

namespace Logili.Infrastructure.Crm;
internal sealed class Inbox(CrmDbContext db) : IInbox
{
    public Task<List<InboxRow>> Read(int page, CancellationToken ct) => db.Database.SqlQuery<InboxRow>($"""
 SELECT e.Id,e.Buyer,e.Contact,e.Permission,e.HomeId,h.Title,h.City,h.Locality,e.Created,e.Stage,e.Note,e.ShareRef
 FROM crm.Enquiries e JOIN catalog.Homes h ON h.Id=e.HomeId
 ORDER BY e.Created DESC,e.Id OFFSET {page * DeskHandler.Size} ROWS FETCH NEXT {DeskHandler.Size} ROWS ONLY
 """).ToListAsync(ct);
    public async Task<int> Count(CancellationToken ct) => (await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM crm.Enquiries").ToListAsync(ct)).Single();
    public async Task<bool> Update(Guid id, string stage, string note, CancellationToken ct) => await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE crm.Enquiries SET Stage={stage},Note={note} WHERE Id={id}", ct) == 1;
}

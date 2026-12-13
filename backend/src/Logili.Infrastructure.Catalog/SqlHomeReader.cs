using Microsoft.EntityFrameworkCore;
using Logili.Application.Catalog;

namespace Logili.Infrastructure.Catalog;
internal sealed class SqlHomeReader(CatalogDbContext db) : IHomeReader
{
    public Task<List<Home>> Search(SearchHomesQuery q, CancellationToken ct)
    {
        var limit = SearchHomesHandler.PageSize;
        return db.Database.SqlQuery<Home>($"""
 SELECT Id,Title,City,Locality,Kind,Beds,Sqft,Paise,Photo FROM catalog.Homes
 WHERE Published=1 AND ({q.City} IS NULL OR City={q.City}) AND ({q.Locality} IS NULL OR Locality={q.Locality})
 AND ({q.Kind} IS NULL OR Kind={q.Kind}) AND ({q.Beds} IS NULL OR Beds={q.Beds})
 AND ({q.MaxPaise} IS NULL OR Paise<={q.MaxPaise})
 ORDER BY Paise,Id OFFSET {q.Page * limit} ROWS FETCH NEXT {limit + 1} ROWS ONLY
 """).ToListAsync(ct);
    }

    public async Task<Home?> Find(int id, CancellationToken ct) => (await db.Database.SqlQuery<Home>($"SELECT Id,Title,City,Locality,Kind,Beds,Sqft,Paise,Photo FROM catalog.Homes WHERE Id={id} AND Published=1").ToListAsync(ct)).SingleOrDefault();
}

using Logili.Application.Enquiries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Logili.Infrastructure.Crm;
internal sealed class EnquiryStore(CrmDbContext db) : IEnquiryStore
{
    public async Task<Guid?> Save(Enquiry c, string digest, CancellationToken ct)
    {
        await db.Database.OpenConnectionAsync(ct);
        await using var cmd = new SqlCommand("""
 SET XACT_ABORT ON;
 BEGIN TRAN;
 DECLARE @receipt uniqueidentifier,@previous char(64);
 SELECT @receipt=Id,@previous=Digest FROM crm.Enquiries WITH(UPDLOCK,HOLDLOCK)
 WHERE FormScope=@scope AND RequestKey=@key;
 IF @receipt IS NOT NULL
 BEGIN
 COMMIT;
 SELECT IIF(@previous=@digest,@receipt,CONVERT(uniqueidentifier,0x00000000000000000000000000000000));
 RETURN;
 END;
 IF NOT EXISTS (SELECT 1 FROM catalog.Homes WITH(HOLDLOCK) WHERE Id=@home AND Published=1)
 BEGIN ROLLBACK; SELECT NULL; RETURN; END;
 SET @receipt=NEWID();
 INSERT crm.Enquiries(Id,FormScope,RequestKey,Digest,HomeId,Buyer,Contact,Permission,ShareRef)
 VALUES(@receipt,@scope,@key,@digest,@home,@buyer,@contact,1,@share);
 COMMIT;
 SELECT @receipt;
 """, (SqlConnection)db.Database.GetDbConnection());
        cmd.Parameters.AddWithValue("@scope", c.Scope);
        cmd.Parameters.AddWithValue("@key", c.Key);
        cmd.Parameters.AddWithValue("@digest", digest);
        cmd.Parameters.AddWithValue("@buyer", c.Buyer);
        cmd.Parameters.AddWithValue("@contact", c.Contact);
        cmd.Parameters.AddWithValue("@home", c.HomeId);
        cmd.Parameters.Add("@share", SqlDbType.VarChar, 128).Value = (object? )c.ShareRef ?? DBNull.Value;
        return await cmd.ExecuteScalarAsync(ct) as Guid? ;
    }
}

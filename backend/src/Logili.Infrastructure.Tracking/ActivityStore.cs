using Logili.Application.Tracking;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Security.Cryptography;

namespace Logili.Infrastructure.Tracking;
internal sealed class ActivityStore(TrackingDbContext db) : IActivityStore
{
    public async Task<Guid> Allow()
    {
        var id = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT tracking.Grants(Id,Expires) VALUES({id},DATEADD(day,30,SYSUTCDATETIME()))");
        return id;
    }

    public Task Withdraw(Guid grant) => db.Database.ExecuteSqlInterpolatedAsync($"UPDATE tracking.Grants SET Revoked=1 WHERE Id={grant}");
    private async Task<SqlCommand> Command(string sql, CancellationToken ct = default)
    {
        await db.Database.OpenConnectionAsync(ct);
        return new SqlCommand(sql, (SqlConnection)db.Database.GetDbConnection())
        {
            CommandTimeout = 4
        };
    }

    public async Task<bool> Record(Guid grant, Signal signal)
    {
        await using var cmd = await Command("""
 SET XACT_ABORT ON;
 BEGIN TRAN;
 DECLARE @now datetime2=SYSUTCDATETIME(), @sid uniqueidentifier, @last datetime2;
 IF NOT EXISTS(SELECT 1 FROM tracking.Grants WITH(UPDLOCK,HOLDLOCK)
 WHERE Id=@g AND Revoked=0 AND Expires>@now)
 BEGIN ROLLBACK; SELECT 0; RETURN; END;
 IF EXISTS(SELECT 1 FROM tracking.Activity WITH(UPDLOCK,HOLDLOCK) WHERE EventId=@event)
 BEGIN COMMIT; SELECT 1; RETURN; END;
 SELECT TOP(1) @sid=Id FROM tracking.Sessions WHERE GrantId=@g AND LastSeen>DATEADD(minute,-30,@now) ORDER BY LastSeen DESC;
 IF @sid IS NULL
 BEGIN
 SET @sid=NEWID();
 INSERT tracking.Sessions(Id,GrantId,Started,LastSeen,Shared) VALUES(@sid,@g,@now,@now,@ref);
 END;
 IF @kind='active'
 BEGIN
 SELECT @last=COALESCE(MAX(CASE WHEN Kind='active' THEN Seen END),MIN(Seen),@now)
 FROM tracking.Activity WHERE SessionId=@sid;
 SET @secs=GREATEST(0,LEAST(@secs,DATEDIFF(second,@last,@now)));
 END;
 UPDATE tracking.Sessions SET LastSeen=@now WHERE Id=@sid;
 INSERT tracking.Activity(EventId,SessionId,Kind,HomeId,Detail,Seconds,Seen)
 VALUES(@event,@sid,@kind,@home,@detail,@secs,@now);
 COMMIT;
 SELECT 1;
 """);
        cmd.Parameters.AddWithValue("@g", grant);
        cmd.Parameters.AddWithValue("@event", signal.EventId);
        cmd.Parameters.AddWithValue("@kind", signal.Kind);
        cmd.Parameters.Add("@home", SqlDbType.Int).Value = (object? )signal.HomeId ?? DBNull.Value;
        cmd.Parameters.AddWithValue("@detail", signal.Detail);
        cmd.Parameters.AddWithValue("@secs", signal.Seconds);
        cmd.Parameters.AddWithValue("@ref", Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
        return (int)(await cmd.ExecuteScalarAsync())! == 1;
    }

    public async Task<string?> Reference(Guid grant)
    {
        await using var cmd = await Command("""
 SELECT TOP(1) s.Shared FROM tracking.Sessions s JOIN tracking.Grants g ON g.Id=s.GrantId
 WHERE g.Id=@g AND g.Revoked=0 AND g.Expires>SYSUTCDATETIME()
 AND s.LastSeen>DATEADD(minute,-30,SYSUTCDATETIME()) ORDER BY s.LastSeen DESC
 """);
        cmd.Parameters.AddWithValue("@g", grant);
        return await cmd.ExecuteScalarAsync() as string;
    }

    public async Task<string> Read(Guid? session, string? reference, CancellationToken ct)
    {
        await using var cmd = await Command("""
 SELECT (SELECT TOP(100) s.Id id,s.Started started,s.LastSeen lastSeen,
 CAST(CASE WHEN EXISTS(SELECT 1 FROM tracking.Sessions prev WHERE prev.GrantId=s.GrantId AND prev.Started<s.Started) THEN 1 ELSE 0 END AS bit) returningBrowser,
 (SELECT SUM(a.Seconds) FROM tracking.Activity a WHERE a.SessionId=s.Id) seconds,
 JSON_QUERY((SELECT TOP (500) Kind kind,HomeId homeId,Detail detail,Seconds seconds,Seen seen
 FROM tracking.Activity WHERE SessionId=s.Id AND (@id IS NOT NULL OR @ref IS NOT NULL)
 ORDER BY Seq FOR JSON PATH)) events
 FROM tracking.Sessions s JOIN tracking.Grants g ON g.Id=s.GrantId
 WHERE g.Revoked=0 AND g.Expires>SYSUTCDATETIME() AND (@id IS NULL OR s.Id=@id)
 AND (@ref IS NULL OR s.Shared=@ref) ORDER BY s.LastSeen DESC FOR JSON PATH)
 """, ct);
        cmd.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = (object? )session ?? DBNull.Value;
        cmd.Parameters.Add("@ref", SqlDbType.VarChar, 128).Value = (object? )reference ?? DBNull.Value;
        return await cmd.ExecuteScalarAsync(ct) as string ?? "[]";
    }
}

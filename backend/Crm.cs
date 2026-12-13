using Microsoft.Data.SqlClient;
using Dapper;
using System.Text.RegularExpressions;

record Enquiry(int Property,string Name,string Contact,bool Permission,bool Link,DateTimeOffset? Appointment);
record Change(string Stage,int? OwnerId,string Notes,DateTimeOffset? Appointment,bool Permission);
record Listing(long Price,bool Active);
static class Crm {
 public static void Map(WebApplication app){
 app.MapPost("/api/enquiries",async(Enquiry e,HttpContext c,SqlConnection db)=>{
 if(e.Name?.Trim().Length is null or <2 or >80 || e.Contact is not {Length:>=7 and <=120} ||
 !Regex.IsMatch(e.Contact,@"^(\+?[0-9]{9,15}|[^\s@]+@[^\s@]+\.[^\s@]+)$")||!e.Permission||
 e.Appointment<=DateTimeOffset.UtcNow)return Results.BadRequest();
 var id=await db.ExecuteScalarAsync<int>("""
 insert Lead(PropertyId,Name,Contact,Permission,VisitorId,Appointment,Stage)
 output inserted.Id
 select Id,@Name,@Contact,1,(select Id from Visitor with(holdlock) where Id=@visitor and Withdrawn=0),
 @slot,iif(@slot is null,'New','Visit') from Property where Id=@Property and Active=1
 """,new{e.Name,e.Contact,e.Property,visitor=e.Link?ActivityApi.Browser(c):null,slot=e.Appointment?.UtcDateTime});
 return id>0?Results.Ok(new{id}):Results.NotFound();
 }).RequireRateLimiting("write");

 var staff=app.MapGroup("/api/staff").RequireAuthorization();
 staff.MapGet("/overview",async(SqlConnection db)=>await db.QuerySingleAsync("""
 select (select count(*) from Property where Active=1) Homes,(select count(*) from Lead) Leads,
 (select count(*) from Lead where Appointment>sysutcdatetime()) Visits,
 (select count(distinct VisitorId) from Activity where Created>dateadd(minute,-5,sysutcdatetime())) Live
 """));
 staff.MapGet("/agents",async(SqlConnection db)=>await db.QueryAsync("select * from Staff"));
 staff.MapGet("/visitors",async(SqlConnection db)=>await db.QueryAsync("""
 select top 60 VisitorId,max(Created) LastSeen,sum(Seconds) Seconds,count(distinct SessionId) Sessions,
 count(distinct PropertyId) Homes from Activity where Created>dateadd(day,-1,sysutcdatetime())
 group by VisitorId order by LastSeen desc
 """));
 staff.MapGet("/journey/{id:guid}",async(Guid id,SqlConnection db)=>await db.QueryAsync("""
 select top 120 a.Kind,a.Detail,a.Seconds,a.Created,p.Title,p.Area,a.Points,a.SessionId from Activity a
 left join Property p on p.Id=a.PropertyId where VisitorId=@id order by Created desc
 """,new{id}));
 staff.MapGet("/leads",async(SqlConnection db,string? q,int? page)=>await db.QueryAsync("""
 select l.*,p.Title,p.Area,iif(s.Total>100,100,coalesce(s.Total,0)) Score from
 (select * from Lead where @q is null or Name like @q or Stage like @q order by Id desc offset @skip rows fetch next 40 rows only) l
 join Property p on p.Id=l.PropertyId
 outer apply (select sum(t.Pts) Total from (
 select PropertyId,Kind,max(Points) Pts from Activity where VisitorId=l.VisitorId and Created>dateadd(day,-30,sysutcdatetime())
 group by PropertyId,Kind) t) s order by l.Id desc
 """,new{q=string.IsNullOrWhiteSpace(q)?null:"%"+q+"%",skip=Math.Clamp(page??0,0,50000)*40}));
 staff.MapPut("/leads/{id:int}",async(int id,Change v,SqlConnection db)=>{
 if(v.Stage is not ("New" or "Contacted" or "Qualified" or "Visit" or "Negotiation" or "Won" or "Lost")||v.Notes is not {Length:<=1000})return Results.BadRequest();
 var count=await db.ExecuteAsync("""
 update Lead set Stage=@Stage,OwnerId=@OwnerId,Notes=@Notes,Appointment=@slot,Permission=iif(@Permission=0,0,Permission)
 output 'lead', inserted.Id into Audit(ActionName,Target)
 where Id=@id and (@OwnerId is null or exists(select 1 from Staff where Id=@OwnerId))
 """,new{id,v.Stage,v.OwnerId,v.Notes,v.Permission,slot=v.Appointment?.UtcDateTime});
 return count>0?Results.Ok():Results.NotFound();
 });
 staff.MapGet("/inventory",async(SqlConnection db,int? page)=>await db.QueryAsync("select * from Property order by Id offset @skip rows fetch next 40 rows only",new{skip=Math.Clamp(page??0,0,50000)*40}));
 staff.MapPut("/inventory/{id:int}",async(int id,Listing v,SqlConnection db)=>{
 if(v.Price<=0||v.Price>100000000000)return Results.BadRequest();
 var n=await db.ExecuteAsync("update Property set Price=@Price,Active=@Active output 'property',inserted.Id into Audit(ActionName,Target) where Id=@id",new{id,v.Price,v.Active});
 return n>0?Results.Ok():Results.NotFound();
 });
 staff.MapGet("/reports",async(SqlConnection db)=>await db.QueryAsync("select c.Name,l.Stage,count(*) Total from Lead l join Property p on p.Id=l.PropertyId join City c on c.Id=p.CityId group by c.Name,l.Stage order by c.Name"));
 }
}

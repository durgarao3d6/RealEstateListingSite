using Microsoft.Data.SqlClient;
using Dapper;

record Hit(Guid Id,Guid Session,int? Property,string Kind,string? Detail,int Seconds);
static class ActivityApi {
 public static Guid? Browser(HttpContext c)=>Guid.TryParse(c.Request.Cookies["lg"],out var id)?id:null;
 public static void Map(WebApplication app){
 var api=app.MapGroup("/api/events").RequireRateLimiting("write");
 api.MapPost("/allow",async(HttpContext c,SqlConnection db)=>{
 var id=Browser(c)??Guid.NewGuid();
 if(!await db.ExecuteScalarAsync<bool>("select count(*) from Visitor where Id=@id and Withdrawn=0",new{id})){
 id=Guid.NewGuid();
 await db.ExecuteAsync("insert Visitor(Id) values(@id)",new{id});
 }
 c.Response.Cookies.Append("lg",id.ToString(),new(){HttpOnly=true,SameSite=SameSiteMode.Strict,Path="/",MaxAge=TimeSpan.FromDays(90),Secure=c.Request.IsHttps});
 });
 api.MapPost("/forget",async(HttpContext c,SqlConnection db)=>{
 await db.ExecuteAsync("""
 set xact_abort on;begin transaction;
 update Visitor set Withdrawn=1 where Id=@id;
 update Lead set VisitorId=null where VisitorId=@id;
 delete Activity where VisitorId=@id;
 commit;
 """,new{id=Browser(c)});
 c.Response.Cookies.Delete("lg",new(){Path="/"});
 });
 api.MapPost("",async(Hit h,HttpContext c,SqlConnection db)=>{
 if(Browser(c) is not Guid visitor)return Results.Forbid();
 if(h.Id==Guid.Empty||h.Session==Guid.Empty||h.Kind is not ("view" or "search" or "active" or "save" or "compare" or "emi" or "gallery" or "plan" or "enquiry" or "brochure" or "call" or "whatsapp")||h.Seconds is <0 or >30)return Results.BadRequest();
 try{
 await db.ExecuteAsync("""
 insert Activity(Id,VisitorId,SessionId,PropertyId,Kind,Detail,Seconds)
 select @Id,@visitor,@Session,@Property,@Kind,@detail,@Seconds from Visitor with(holdlock)
 where Id=@visitor and Withdrawn=0 and (@Property is null or exists(select 1 from Property where Id=@Property))
 """,new{visitor,h.Id,h.Session,h.Property,h.Kind,detail=h.Detail is {Length:<=120}?h.Detail:"",Seconds=h.Kind=="active"?h.Seconds:0});
 }catch(SqlException e) when(e.Number is 2627 or 2601){}
 return Results.Accepted();
 });
 }
}

class ScoringWorker(IConfiguration config,ILogger<ScoringWorker> log):BackgroundService {
 protected override async Task ExecuteAsync(CancellationToken stop){
 while(!stop.IsCancellationRequested){
 try{
 await using var db=new SqlConnection(config["ConnectionStrings:Logili"]);
 var n=await db.ExecuteAsync("""
 ;with batch as (select top(500) * from Activity with(updlock,readpast,readcommittedlock)
 where Points is null order by Created)
 update batch set Points=case Kind when 'view' then 2 when 'save' then 12 when 'emi' then 10
 when 'brochure' then 15 when 'compare' then 5 when 'enquiry' then 25 else 0 end
 """);
 if(n==500)continue;
 }catch(Exception e){log.LogError(e,"Scoring batch failed");}
 await Task.Delay(1500,stop);
 }
 }
}

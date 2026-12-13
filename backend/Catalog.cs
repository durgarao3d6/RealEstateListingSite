using Microsoft.Data.SqlClient;
using Dapper;

static class Catalog {
 public static void Map(WebApplication app){
 app.MapGet("/api/cities",async(SqlConnection db)=>await db.QueryAsync("select * from City order by Id"));
 app.MapGet("/api/homes/{id:int}",async(int id,SqlConnection db)=>{
 var home=await db.QueryFirstOrDefaultAsync("select p.*,c.Name City from Property p join City c on c.Id=p.CityId where p.Id=@id and Active=1",new{id});
 return home is null?Results.NotFound():Results.Ok((object)home);
 });
 app.MapGet("/api/homes",async(SqlConnection db,int? city,string? q,int? beds,string? kind,long? max,bool? rent,bool? ready,int? page,string? sort)=>{
 var order=sort switch{"low"=>"Price, p.Id","high"=>"Price desc,p.Id",_=>"p.Id"};
 return await db.QueryAsync("""
 select p.*,c.Name City,count(*) over() Total from Property p join City c on c.Id=p.CityId
 where Active=1 and Rent=@rent and (@city is null or CityId=@city)
 and (@beds is null or Beds=@beds) and (@kind is null or Kind=@kind)
 and (@max is null or Price<=@max) and (@ready is null or Ready=@ready)
 and (@q is null or Area like @q or Title like @q or c.Name like @q)
 """+" order by "+order+" offset @skip rows fetch next 12 rows only option(recompile)",
 new{city,beds,kind,max,ready,rent=rent??false,q=q==null?null:"%"+q[..Math.Min(q.Length,80)]+"%",skip=Math.Clamp(page??0,0,100000)*12});
 });
 }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Dapper;

var b=WebApplication.CreateBuilder(args);
var cs=b.Configuration["ConnectionStrings:Logili"]??throw new Exception("Set connection string");
var password=b.Configuration["StaffPassword"]??"";
if(password.Length<14)throw new Exception("Use a long StaffPassword");
b.Services.AddDbContext<Database>(o=>o.UseSqlServer(cs));
b.Services.AddScoped(_=>new SqlConnection(cs));
b.Services.AddAuthentication("staff").AddCookie("staff",o=>{
 o.Cookie.SameSite=SameSiteMode.Strict;
 o.ExpireTimeSpan=TimeSpan.FromHours(4);
 o.Events.OnRedirectToLogin=c=>{c.Response.StatusCode=401;return Task.CompletedTask;};
});
b.Services.AddAuthorization();
b.Services.AddRateLimiter(o=>{
 o.RejectionStatusCode=429;
 foreach(var (name,count) in new[]{("login",8),("write",150)})
 o.AddPolicy(name,c=>System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
 c.Connection.RemoteIpAddress?.ToString()??"local",_=>new(){PermitLimit=count,Window=TimeSpan.FromMinutes(1)}));
});
var mode=b.Configuration["Mode"]??"api";
if(mode=="worker") b.Services.AddHostedService<ScoringWorker>();
var app=b.Build();
if(mode=="init"){
 using var scope=app.Services.CreateScope();
 await scope.ServiceProvider.GetRequiredService<Database>().Database.MigrateAsync();
 await Seed.Run(scope.ServiceProvider.GetRequiredService<SqlConnection>());
 return;
}
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.Use(async(c,next)=>{
 c.Response.Headers.CacheControl="no-store";
 if(c.Request.Method!="GET" && c.Request.Headers["X-Logili"]!="1"){c.Response.StatusCode=403;return;}
 await next();
});
app.MapGet("/health",async(SqlConnection db)=>await db.ExecuteScalarAsync<int>("select count(*) from City"));
if(mode=="events") ActivityApi.Map(app);
if(mode=="api"){
 app.MapPost("/api/login",async(Login body,HttpContext ctx)=>{
 if(!CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(body.Password??"")),SHA256.HashData(Encoding.UTF8.GetBytes(password))))return Results.Unauthorized();
 await ctx.SignInAsync("staff",new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name,"Demo manager")],"staff")));
 return Results.Ok();
 }).RequireRateLimiting("login");
 app.MapPost("/api/logout",async(HttpContext ctx)=>await ctx.SignOutAsync("staff"));
 Catalog.Map(app);
 Crm.Map(app);
}
app.Run();
record Login(string Password);

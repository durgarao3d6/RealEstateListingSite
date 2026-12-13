using Logili.Infrastructure.Catalog;
using Logili.Presentation.Configuration;

namespace Logili.Api;

public partial class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddLogiliHttp();
        builder.Services.AddCatalog(builder.Configuration.GetConnectionString("Core"));

        var app = builder.Build();
        app.UseLogiliHttp();
        app.Run();
    }
}

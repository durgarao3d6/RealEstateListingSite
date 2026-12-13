using Logili.Presentation.Configuration;

namespace Logili.Tracking.Api;

public partial class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddLogiliHttp();

        var app = builder.Build();
        app.UseLogiliHttp();
        app.Run();
    }
}

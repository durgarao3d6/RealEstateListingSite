using System.Xml.Linq;

namespace Logili.ArchitectureTests;

public sealed class DependencyTests
{
    private static string Source
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Logili.sln")))
                dir = dir.Parent;
            return Path.Combine(dir!.FullName, "src");
        }
    }

    private static readonly Dictionary<string,string[]> References = new()
    {
        ["Domain"] = [],
        ["Contracts"] = [],
        ["Application"] = ["Domain"],
        ["Infrastructure.Catalog"] = ["Application"],
        ["Infrastructure.Crm"] = ["Application"],
        ["Infrastructure.Delivery"] = ["Application"],
        ["Infrastructure.Reporting"] = ["Application"],
        ["Infrastructure.Tracking"] = ["Application"],
        ["Presentation"] = ["Contracts", "Application"],
        ["Api"] = ["Application", "Contracts", "Presentation", "Infrastructure.Catalog",
            "Infrastructure.Crm", "Infrastructure.Delivery", "Infrastructure.Reporting"],
        ["Tracking.Api"] = ["Application", "Contracts", "Presentation", "Infrastructure.Tracking"],
        ["Worker"] = ["Application", "Infrastructure.Catalog", "Infrastructure.Crm",
            "Infrastructure.Delivery", "Infrastructure.Reporting", "Infrastructure.Tracking"]
    };

    [Fact]
    public void DependenciesPointInward()
    {
        var projects = Directory.GetFiles(Source, "*.csproj", SearchOption.AllDirectories);
        Assert.Equal(References.Count, projects.Length);
        foreach (var project in projects)
        {
            var name = Path.GetFileNameWithoutExtension(project)["Logili.".Length..];
            var xml = XDocument.Load(project);
            var actual = xml.Descendants("ProjectReference")
                .Select(x => Path.GetFileNameWithoutExtension(x.Attribute("Include")!.Value)["Logili.".Length..]);
            Assert.Equal(References[name].Order(), actual.Order());
            if (name is "Domain" or "Application" or "Contracts")
            {
                Assert.Empty(xml.Descendants("FrameworkReference"));
                Assert.Empty(xml.Descendants("PackageReference"));
            }
        }
    }

    [Fact]
    public void TrackingCannotReachMarketplaceAdaptersThroughProjectReferences()
    {
        var props = XDocument.Load(Path.Combine(Source, "..", "Directory.Build.props"));
        Assert.Equal("true", props.Descendants("DisableTransitiveProjectReferences").Single().Value);
        var pending = new Stack<string>();
        var seen = new HashSet<string>();
        pending.Push(Path.Combine(Source, "Logili.Tracking.Api", "Logili.Tracking.Api.csproj"));
        while (pending.TryPop(out var project))
        {
            if (!seen.Add(project)) continue;
            var name = Path.GetFileNameWithoutExtension(project);
            if (name.StartsWith("Logili.Infrastructure", StringComparison.Ordinal))
                Assert.Equal("Logili.Infrastructure.Tracking", name);
            var xml = XDocument.Load(project);
            Assert.Empty(xml.Descendants("Reference"));
            foreach (var item in xml.Descendants("ProjectReference"))
                pending.Push(Path.GetFullPath(item.Attribute("Include")!.Value, Path.GetDirectoryName(project)!));
        }
    }

    [Fact]
    public void HostsUseMvcAndControllersAvoidPersistence()
    {
        foreach (var host in new[] { "Api", "Tracking.Api" })
        {
            var root = Path.Combine(Source, "Logili." + host);
            var files = Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories);
            foreach (var file in files)
                Assert.DoesNotMatch(@"\.Map(Get|Post|Put|Patch|Delete|Methods|Group)\s*\(", File.ReadAllText(file));
            var controllers = Directory.GetFiles(Path.Combine(root, "Controllers"), "*Controller.cs", SearchOption.AllDirectories);
            Assert.NotEmpty(controllers);
            foreach (var controller in controllers)
            {
                var code = File.ReadAllText(controller);
                Assert.Contains("[ApiController]", code);
                Assert.Contains("ControllerBase", code);
                Assert.DoesNotMatch(@"(Infrastructure|DbContext|Dapper|SqlConnection|EntityFrameworkCore)", code);
            }
        }
    }
}

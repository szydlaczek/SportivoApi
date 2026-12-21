using System.Xml.Linq;
using Xunit;

namespace Sportivo.Architecture;

public class BoundaryTests
{
    [Fact]
    public void Production_project_references_respect_module_boundaries()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "SportivoApi.slnx")))
            root = root.Parent;
        Assert.NotNull(root);
        var src = Path.Combine(root.FullName, "src");
        var projects = Directory.GetFiles(src, "*.csproj", SearchOption.AllDirectories);
        Assert.NotEmpty(projects);
        foreach (var project in projects)
        {
            foreach (var reference in XDocument.Load(project).Descendants("ProjectReference"))
            {
                var include = reference.Attribute("Include")!.Value.Replace('\\', '/');
                var target = Path.GetFullPath(include, Path.GetDirectoryName(project)!);
                Assert.Contains(target, projects);
                var from = Path.GetRelativePath(src, project).Replace('\\', '/');
                var to = Path.GetRelativePath(src, target).Replace('\\', '/');
                Assert.True(Allowed(from, to), $"{from} -> {to}");
            }
        }
    }

    [Theory]
    [InlineData("Platform/P.csproj", "Modules/A/A.csproj", false)]
    [InlineData("Modules/B/B.csproj", "Modules/A/A.csproj", false)]
    [InlineData("Modules/B/B.csproj", "Modules/A/A.Contracts.csproj", true)]
    [InlineData("Modules/B/B.csproj", "Host/H.csproj", false)]
    [InlineData("Host/H.csproj", "Modules/A/A.csproj", true)]
    public void Reference_policy(string from, string to, bool expected) =>
        Assert.Equal(expected, Allowed(from, to));

    private static bool Allowed(string from, string to)
    {
        if (to.StartsWith("Platform/")) return true;
        if (!to.StartsWith("Modules/")) return false;
        if (from.StartsWith("Host/")) return true;
        if (!from.StartsWith("Modules/") || from.EndsWith(".Contracts.csproj")) return false;
        return from.Split('/')[1] == to.Split('/')[1] || to.EndsWith(".Contracts.csproj");
    }
}

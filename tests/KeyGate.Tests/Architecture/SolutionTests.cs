using System.Xml.Linq;

namespace KeyGate.Tests.Architecture;

public class SolutionTests
{
    [Fact(DisplayName = "ARCH-01 the solution holds the five KeyGate projects targeting .NET 10")]
    public void ListSolutionProjects()
    {
        var projects = XDocument.Load(Path.Combine(RepositoryFiles.Root, "KeyGate.slnx"))
            .Descendants("Project")
            .Select(project => Path.GetFileNameWithoutExtension(project.Attribute("Path")!.Value))
            .ToArray();
        var framework = XDocument.Load(Path.Combine(RepositoryFiles.Root, "Directory.Build.props"))
            .Descendants("TargetFramework")
            .Single().Value;

        Assert.Superset(
            new HashSet<string> { "KeyGate.Core", "KeyGate.Repository", "KeyGate.Service", "KeyGate.API", "KeyGate.Tests" },
            projects.ToHashSet());
        Assert.Equal("net10.0", framework);
    }

    [Theory(DisplayName = "ARCH-01 the required technology is referenced by its layer")]
    [InlineData("src/KeyGate.Repository", "Microsoft.EntityFrameworkCore.SqlServer")]
    [InlineData("src/KeyGate.Repository", "Microsoft.AspNetCore.Identity.EntityFrameworkCore")]
    [InlineData("src/KeyGate.Repository", "OpenIddict.EntityFrameworkCore")]
    [InlineData("src/KeyGate.API", "OpenIddict.AspNetCore")]
    public void CheckTechnology(string project, string package)
    {
        Assert.Contains(package, RepositoryFiles.ListReferences(project, "PackageReference"));
    }

    [Fact(DisplayName = "ARCH-01 the API is an ASP.NET Core application")]
    public void CheckWebSdk()
    {
        var sdk = RepositoryFiles.LoadProject("src/KeyGate.API").Root!.Attribute("Sdk")!.Value;

        Assert.Equal("Microsoft.NET.Sdk.Web", sdk);
    }

    [Theory(DisplayName = "ARCH-02 each layer references only the projects it is allowed to")]
    [InlineData("src/KeyGate.Core", new string[0])]
    [InlineData("src/KeyGate.Repository", new[] { "KeyGate.Core" })]
    [InlineData("src/KeyGate.Service", new[] { "KeyGate.Core" })]
    [InlineData("src/KeyGate.API", new[] { "KeyGate.Core", "KeyGate.Repository", "KeyGate.Service" })]
    public void CheckProjectReferences(string project, string[] expected)
    {
        Assert.Equal(expected, RepositoryFiles.ListReferences(project, "ProjectReference"));
    }

    [Fact(DisplayName = "ARCH-02 the API uses the Repository only to register dependencies")]
    public void CheckRepositoryUsage()
    {
        var api = Path.Combine(RepositoryFiles.Root, "src", "KeyGate.API");

        var offenders = Directory.EnumerateFiles(api, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(api, file).Replace('\\', '/'))
            .Where(file => file.EndsWith(".cs", StringComparison.Ordinal) || file.EndsWith(".cshtml", StringComparison.Ordinal))
            .Where(file => !file.StartsWith("bin/", StringComparison.Ordinal) && !file.StartsWith("obj/", StringComparison.Ordinal))
            .Where(file => file != "Program.cs" && !file.StartsWith("Modules/", StringComparison.Ordinal))
            .Where(file => File.ReadAllText(Path.Combine(api, file)).Contains("KeyGate.Repository", StringComparison.Ordinal))
            .ToArray();

        Assert.Empty(offenders);
    }
}

using System.Xml.Linq;
using Xunit;

namespace Nexus.ArchitectureTests;

/// <summary>
/// Enforces the dependency direction from docs/Architecture/Architecture.md (section 3).
/// Rules are read from the .csproj files, so they also hold for projects that contain no types yet.
/// </summary>
public sealed class ProjectReferenceRulesTests
{
    private static readonly IReadOnlyDictionary<string, string[]> AllowedReferences =
        new Dictionary<string, string[]>
        {
            ["Nexus.Domain"] = [],
            ["Nexus.Application"] = ["Nexus.Domain"],
            ["Nexus.Infrastructure"] = ["Nexus.Application", "Nexus.Domain"],
            ["Nexus.Integrations"] = ["Nexus.Application", "Nexus.Domain"],
            ["Nexus.Api"] = ["Nexus.Application", "Nexus.Domain", "Nexus.Infrastructure", "Nexus.Integrations"],
            ["Nexus.Worker"] = ["Nexus.Application", "Nexus.Domain", "Nexus.Infrastructure", "Nexus.Integrations"],
        };

    public static IEnumerable<object[]> SourceProjects() =>
        AllowedReferences.Keys.Select(name => new object[] { name });

    [Theory]
    [MemberData(nameof(SourceProjects))]
    public void Project_references_only_allowed_projects(string project)
    {
        var disallowed = ReadProjectReferences(project)
            .Except(AllowedReferences[project])
            .ToArray();

        Assert.True(
            disallowed.Length == 0,
            $"{project} must not reference: {string.Join(", ", disallowed)}");
    }

    [Fact]
    public void Domain_has_no_package_references()
    {
        var document = XDocument.Load(ProjectFile("Nexus.Domain"));

        Assert.Empty(document.Descendants("PackageReference"));
    }

    [Fact]
    public void Every_source_project_has_a_dependency_rule()
    {
        var actual = new DirectoryInfo(Path.Combine(RepositoryRoot(), "src"))
            .GetDirectories()
            .Select(directory => directory.Name);

        Assert.Empty(actual.Except(AllowedReferences.Keys));
    }

    private static string[] ReadProjectReferences(string project) =>
        XDocument.Load(ProjectFile(project))
            .Descendants("ProjectReference")
            .Select(element => element.Attribute("Include")?.Value ?? string.Empty)
            .Select(include => Path.GetFileNameWithoutExtension(include.Replace('\\', '/')))
            .ToArray();

    private static string ProjectFile(string project) =>
        Path.Combine(RepositoryRoot(), "src", project, project + ".csproj");

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Nexus.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("Nexus.slnx was not found above the test output directory.");
    }
}

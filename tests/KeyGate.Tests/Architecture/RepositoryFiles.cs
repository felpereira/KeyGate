using System.Xml.Linq;

namespace KeyGate.Tests.Architecture;

/// <summary>Reads the solution's own files, located by walking up from the test binaries.</summary>
internal static class RepositoryFiles
{
    public static string Root { get; } = FindRoot();

    public static XDocument LoadProject(string relativeDirectory)
    {
        var directory = Path.Combine(Root, relativeDirectory);
        return XDocument.Load(Directory.GetFiles(directory, "*.csproj").Single());
    }

    public static string[] ListReferences(string relativeDirectory, string element) =>
        LoadProject(relativeDirectory)
            .Descendants(element)
            .Select(reference => reference.Attribute("Include")!.Value)
            .Select(include => element == "ProjectReference"
                ? Path.GetFileNameWithoutExtension(include.Replace('\\', '/'))
                : include)
            .Order(StringComparer.Ordinal)
            .ToArray();

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "KeyGate.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("KeyGate.slnx was not found.");
    }
}

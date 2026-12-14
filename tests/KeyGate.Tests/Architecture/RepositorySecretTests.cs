using System.Text.RegularExpressions;

namespace KeyGate.Tests.Architecture;

public partial class RepositorySecretTests
{
    private static readonly string[] Folders = ["src", "samples"];

    private static IEnumerable<string> ListSourceFiles() =>
        Folders.Select(folder => Path.Combine(RepositoryFiles.Root, folder))
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            .Where(file => !file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"));

    [Fact(DisplayName = "OPS-02 the repository holds no certificate or key file")]
    public void CheckKeyFiles()
    {
        string[] extensions = [".pfx", ".p12", ".pem", ".key", ".cer", ".crt", ".snk"];

        Assert.DoesNotContain(
            ListSourceFiles(), file => extensions.Contains(Path.GetExtension(file).ToLowerInvariant()));
    }

    [Fact(DisplayName = "OPS-02 no source or settings file carries a password or a connection with credentials")]
    public void CheckLiteralSecrets()
    {
        var offenders = ListSourceFiles()
            .Where(file => Path.GetExtension(file) is ".cs" or ".json" or ".cshtml" or ".csproj")
            .Where(file => SecretAssignment().IsMatch(File.ReadAllText(file)))
            .ToList();

        Assert.Empty(offenders);
    }

    [GeneratedRegex("""(Password|Pwd|client_?secret)"?\s*[=:]\s*"?[^"\s;,){}<>]{6,}[";]""", RegexOptions.IgnoreCase)]
    private static partial Regex SecretAssignment();
}

using KeyGate.Core.Settings;

namespace KeyGate.Tests.Architecture;

public class ReadmeTests
{
    private static readonly string Readme = File.ReadAllText(Path.Combine(RepositoryFiles.Root, "README.md"));

    [Theory(DisplayName = "DOC-02 the README covers each subject an operator or integrator needs")]
    [InlineData("## Configuração")]
    [InlineData("## Segredos e certificados")]
    [InlineData("## Migration")]
    [InlineData("## Primeiro administrador")]
    [InlineData("## Cadastrar um client")]
    [InlineData("## Integração com React")]
    [InlineData("## Integração com React Native")]
    [InlineData("## Integração com uma API .NET")]
    public void CheckSection(string heading) => Assert.Contains(heading + "\n", Readme.ReplaceLineEndings("\n"));

    [Fact(DisplayName = "DOC-02 the README names every setting of the service")]
    public void CheckSettings()
    {
        var missing = typeof(KeyGateOptions).GetProperties()
            .Select(property => property.Name)
            .Where(name => !Readme.Contains($"KeyGate__{name}", StringComparison.Ordinal));

        Assert.Empty(missing);
    }
}

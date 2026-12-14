using System.Reflection;

namespace KeyGate.Tests.Architecture;

public class LayerContentTests
{
    private static readonly string[] Layers = ["KeyGate.Core", "KeyGate.Repository", "KeyGate.Service", "KeyGate.API"];

    [Theory(DisplayName = "ARCH-05 each kind of type lives in its own layer")]
    [InlineData("Request", "KeyGate.Core")]
    [InlineData("Response", "KeyGate.Core")]
    [InlineData("Definition", "KeyGate.Core")]
    [InlineData("Mapper", "KeyGate.Service")]
    [InlineData("Validator", "KeyGate.Service")]
    [InlineData("Controller", "KeyGate.API")]
    [InlineData("Module", "KeyGate.API")]
    public void CheckTypePlacement(string suffix, string layer)
    {
        var owners = Layers
            .Where(name => Assembly.Load(name).GetTypes().Any(type => !type.IsNested
                && type.Name.Split('`')[0].EndsWith(suffix, StringComparison.Ordinal)))
            .ToList();

        Assert.Equal([layer], owners);
    }

    [Fact(DisplayName = "ARCH-05 the contracts of services and repositories are declared in Core")]
    public void CheckContracts()
    {
        var offenders =
            from layer in Layers.Skip(1)
            from type in Assembly.Load(layer).GetTypes()
            where type.IsInterface && (type.Name.EndsWith("Service", StringComparison.Ordinal)
                || type.Name.EndsWith("Repository", StringComparison.Ordinal))
            select type.FullName;

        Assert.Empty(offenders);
    }
}

using System.Reflection;

namespace KeyGate.Tests.Architecture;

public class CodeRuleTests
{
    private static readonly string[] Layers = ["KeyGate.Core", "KeyGate.Repository", "KeyGate.Service", "KeyGate.API"];

    [Fact(DisplayName = "ARCH-06 every method name starts with a verb")]
    public void CheckMethodNames()
    {
        var types = Layers.SelectMany(layer => Assembly.Load(layer).GetTypes());

        Assert.Empty(NamingRules.FindUnnamedByVerb(types));
    }

    [Fact(DisplayName = "ARCH-06 the naming rule flags a method that does not start with a verb")]
    public void CheckNamingRule()
    {
        var offenders = NamingRules.FindUnnamedByVerb([typeof(NamingSample)]);

        Assert.Equal([$"{typeof(NamingSample).FullName}.UserData"], offenders);
    }

    [Fact(DisplayName = "ARCH-06 asynchronous contracts of Core accept a CancellationToken")]
    public void CheckCancellationTokens()
    {
        var offenders =
            from type in Assembly.Load("KeyGate.Core").GetTypes()
            where type.IsInterface
            from method in type.GetMethods()
            where typeof(Task).IsAssignableFrom(method.ReturnType)
                && method.GetParameters().All(parameter => parameter.ParameterType != typeof(CancellationToken))
            select $"{type.Name}.{method.Name}";

        Assert.Empty(offenders);
    }

    [Fact(DisplayName = "ARCH-06 an unforwarded CancellationToken fails the build")]
    public void CheckForwardingAnalyzer()
    {
        var settings = File.ReadAllText(Path.Combine(RepositoryFiles.Root, ".editorconfig"));

        Assert.Contains("dotnet_diagnostic.CA2016.severity = error", settings);
    }

    private sealed class NamingSample
    {
        public static void FetchUser()
        {
        }

        public static void UserData()
        {
        }
    }
}

using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace KeyGate.Tests.Architecture;

public class LayerFlowTests
{
    [Fact(DisplayName = "ARCH-03 no controller or page depends on a DbContext or a repository")]
    public void CheckControllerDependencies()
    {
        var entryPoints = typeof(Program).Assembly.GetTypes()
            .Where(type => typeof(ControllerBase).IsAssignableFrom(type) || typeof(PageModel).IsAssignableFrom(type))
            .ToList();

        var offenders = entryPoints
            .SelectMany(type => type.GetConstructors()
                .SelectMany(constructor => constructor.GetParameters())
                .Where(parameter => typeof(DbContext).IsAssignableFrom(parameter.ParameterType)
                    || parameter.ParameterType.Namespace == "KeyGate.Core.Repositories")
                .Select(parameter => $"{type.Name}({parameter.ParameterType.Name})"))
            .ToList();

        Assert.NotEmpty(entryPoints);
        Assert.Empty(offenders);
    }
}

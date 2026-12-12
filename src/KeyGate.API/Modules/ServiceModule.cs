using Autofac;
using KeyGate.Service;

namespace KeyGate.API.Modules;

public class ServiceModule : Module
{
    protected override void Load(ContainerBuilder builder) =>
        builder.RegisterAssemblyTypes(typeof(SignInService).Assembly)
            .Where(type => type.Name.EndsWith("Service", StringComparison.Ordinal)
                || type.Name.EndsWith("Validator", StringComparison.Ordinal)
                || type.Name.EndsWith("Guard", StringComparison.Ordinal))
            .AsImplementedInterfaces()
            .InstancePerLifetimeScope();
}

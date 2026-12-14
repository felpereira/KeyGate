using Autofac;
using KeyGate.Core.Repositories;
using KeyGate.Repository;
using KeyGate.Repository.Repositories;

namespace KeyGate.API.Modules;

public class RepositoryModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterGeneric(typeof(GenericRepository<>)).As(typeof(IGenericRepository<>))
            .InstancePerLifetimeScope();
        builder.RegisterType<AuditEntryRepository>().As<IAuditEntryRepository>().InstancePerLifetimeScope();
        builder.RegisterType<DatabaseProbe>().As<IDatabaseProbe>().InstancePerLifetimeScope();
        builder.RegisterType<UnitOfWork>().As<IUnitOfWork>().InstancePerLifetimeScope();
    }
}

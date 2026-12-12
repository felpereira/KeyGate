using KeyGate.Core.Entities;
using KeyGate.Repository;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KeyGate.API.Modules;

/// <summary>The registrations that need the DbContext, which only the Repository project knows.</summary>
public static class PersistenceRegistration
{
    public static IServiceCollection AddKeyGatePersistence(
        this IServiceCollection services, IConfiguration configuration) =>
        services.AddDbContext<KeyGateDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("KeyGate")));

    public static IdentityBuilder AddKeyGateStores(this IdentityBuilder identity) =>
        identity.AddEntityFrameworkStores<KeyGateDbContext>();

    public static OpenIddictBuilder AddKeyGateCore(this OpenIddictBuilder openIddict) =>
        openIddict.AddCore(core => core.UseEntityFrameworkCore()
            .UseDbContext<KeyGateDbContext>()
            .ReplaceDefaultEntities<KeyGateClient, KeyGateAuthorization, KeyGateScope, KeyGateToken, Guid>());
}

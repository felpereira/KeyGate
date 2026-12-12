using KeyGate.Core.Entities;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using KeyGate.Core.Settings;
using KeyGate.Service;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;

namespace KeyGate.Tests.Integration;

public sealed class SeedingTests : IAsyncLifetime
{
    private readonly KeyGateFactory _factory = new();

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private Task<(int Applications, int Users, int Clients)> CountAsync() =>
        _factory.ExecuteScopeAsync(async provider => (
            await provider.GetRequiredService<IGenericRepository<Application>>().CountAsync(_ => true, default),
            provider.GetRequiredService<UserManager<KeyGateUser>>().Users.Count(),
            (int)await provider.GetRequiredService<IOpenIddictApplicationManager>().CountAsync()));

    private static async Task RunSeederAsync(IServiceProvider provider) =>
        await provider.GetRequiredService<IAdminSeeder>().SeedAsync(default);

    [Fact(DisplayName = "ADM-06 the first start creates the application, role, temporary admin and public client")]
    public async Task SeedAdministration()
    {
        await _factory.ExecuteScopeAsync(async provider =>
        {
            var users = provider.GetRequiredService<UserManager<KeyGateUser>>();
            var admin = (await users.FindByEmailAsync(KeyGateFactory.AdminEmail))!;
            var client = (KeyGateClient)(await provider.GetRequiredService<IOpenIddictApplicationManager>()
                .FindByClientIdAsync(KeyGateFactory.AdminClientId))!;
            var application = await provider.GetRequiredService<IGenericRepository<Application>>()
                .FetchByIdAsync(client.ApplicationId, default);

            Assert.True(admin.MustChangePassword);
            Assert.True(await provider.GetRequiredService<IAdminDirectory>().IsActiveAdminAsync(admin.Id, default));
            Assert.Equal("keygate", application!.Key);
            Assert.Equal("public", client.ClientType);
        });
    }

    [Theory(DisplayName = "ADM-07 a missing or invalid first-admin setting stops the start and names the key")]
    [InlineData("KeyGate:Seed:Admin:Email", "")]
    [InlineData("KeyGate:Seed:Admin:Password", "short")]
    [InlineData("KeyGate:Seed:Client:RedirectUris:0", "relative/path")]
    public void RefuseToStart(string setting, string value)
    {
        _factory.Settings[setting] = value;

        var failure = Assert.ThrowsAny<Exception>(() => _factory.CreateClient());

        Assert.Contains(
            setting.Replace(":0", "", StringComparison.Ordinal), failure.ToString(), StringComparison.Ordinal);
    }

    [Fact(DisplayName = "ADM-08 starting again neither duplicates records nor overwrites the password")]
    public async Task SeedOnlyOnce()
    {
        var before = await CountAsync();
        var hash = await ReadPasswordHashAsync();

        await _factory.ExecuteScopeAsync(RunSeederAsync);

        Assert.Equal(before, await CountAsync());
        Assert.Equal(hash, await ReadPasswordHashAsync());
    }

    [Fact(DisplayName = "ADM-08 an instance that loses the seeding race starts without duplicates")]
    public async Task SurviveSeedingRace()
    {
        await _factory.ExecuteScopeAsync(async provider =>
        {
            var users = provider.GetRequiredService<UserManager<KeyGateUser>>();
            await users.DeleteAsync((await users.FindByEmailAsync(KeyGateFactory.AdminEmail))!);
        });
        await using var loser = _factory.Services.CreateAsyncScope();
        var services = loser.ServiceProvider;
        // The other instance seeds after this one saw no admin and before it writes.
        var unitOfWork = new RacingUnitOfWork(
            services.GetRequiredService<IUnitOfWork>(), () => _factory.ExecuteScopeAsync(RunSeederAsync));
        var seeder = ActivatorUtilities.CreateInstance<AdminSeederService>(services, unitOfWork);

        await seeder.SeedAsync(default);

        Assert.Equal((1, 1, 1), await CountAsync());
    }

    private Task<string?> ReadPasswordHashAsync() => _factory.ExecuteScopeAsync(async provider =>
        (await provider.GetRequiredService<UserManager<KeyGateUser>>()
            .FindByEmailAsync(KeyGateFactory.AdminEmail))!.PasswordHash);

    private sealed class RacingUnitOfWork(IUnitOfWork inner, Func<Task> competitor) : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken cancellationToken) => inner.SaveChangesAsync(cancellationToken);

        public void ClearChanges() => inner.ClearChanges();

        public async Task ExecuteInTransactionAsync(
            Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
        {
            await competitor();
            await inner.ExecuteInTransactionAsync(operation, cancellationToken);
        }
    }
}

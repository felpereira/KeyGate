using KeyGate.Core.Entities;
using KeyGate.Core.Repositories;
using KeyGate.Repository;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace KeyGate.Tests.Integration;

/// <summary>KeyGate hosted in memory over SQLite, with the certificates and issuer production requires.</summary>
public class KeyGateFactory : WebApplicationFactory<Program>
{
    public const string Password = "correct horse battery staple";
    public const string AdminEmail = "admin@example.com";
    public const string AdminClientId = "keygate-admin";
    public const string RedirectUri = "https://app.example/callback";
    public const string PostLogoutRedirectUri = "https://app.example/signed-out";

    private readonly SqliteDatabase _database;
    private readonly bool _ownsDatabase;

    public KeyGateFactory()
    {
        _database = new SqliteDatabase();
        _ownsDatabase = true;
    }

    private KeyGateFactory(SqliteDatabase database) => _database = database;

    /// <summary>A second instance of the service: its own host, the same database and certificates.</summary>
    public KeyGateFactory CreateInstance() => new(_database);

    internal AdjustableTimeProvider Time { get; } = new();

    internal LogCapture Logs { get; } = new();

    internal DatabaseOutage Outage { get; } = new();

    public Dictionary<string, string?> Settings { get; } = new()
    {
        ["ConnectionStrings:KeyGate"] = "Server=unused;Database=unused",
        ["KeyGate:Issuer"] = "https://localhost/",
        // Tests sign in far more often than a person; LOGIN-06 lowers this.
        ["KeyGate:SignInAttemptsPerMinute"] = "1000",
        ["KeyGate:Certificates:Signing:0:Path"] = TestCertificates.Signing,
        ["KeyGate:Certificates:Signing:0:Password"] = TestCertificates.Password,
        ["KeyGate:Certificates:Encryption:0:Path"] = TestCertificates.Encryption,
        ["KeyGate:Certificates:Encryption:0:Password"] = TestCertificates.Password,
        ["KeyGate:Certificates:DataProtection:0:Path"] = TestCertificates.DataProtection,
        ["KeyGate:Certificates:DataProtection:0:Password"] = TestCertificates.Password,
        ["KeyGate:Seed:Admin:Email"] = AdminEmail,
        ["KeyGate:Seed:Admin:DisplayName"] = "First Admin",
        ["KeyGate:Seed:Admin:Password"] = Password,
        ["KeyGate:Seed:Client:RedirectUris:0"] = RedirectUri
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        foreach (var (key, value) in Settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<KeyGateDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<KeyGateDbContext>>();
            services.AddDbContext<KeyGateDbContext>(options => options
                .UseSqlite(_database.ConnectionString)
                .AddInterceptors(Outage));
            services.AddSingleton<IStartupFilter, ClientAddressFilter>();
            services.AddSingleton<ILoggerProvider>(Logs);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Time);
        });
    }

    public HttpClient CreateBrowser() =>
        CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

    public async Task<T> ExecuteScopeAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = Services.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    public Task ExecuteScopeAsync(Func<IServiceProvider, Task> action) =>
        ExecuteScopeAsync(async provider =>
        {
            await action(provider);
            return true;
        });

    public Task<KeyGateUser> CreateUserAsync(string email, bool mustChangePassword = false) =>
        ExecuteScopeAsync(async provider =>
        {
            var user = new KeyGateUser
            {
                UserName = email,
                Email = email,
                DisplayName = "Test User",
                MustChangePassword = mustChangePassword
            };
            var result = await provider.GetRequiredService<UserManager<KeyGateUser>>().CreateAsync(user, Password);
            Assert.True(result.Succeeded, string.Join(' ', result.Errors.Select(error => error.Description)));
            return user;
        });

    public Task<Application> CreateApplicationAsync(string key) =>
        ExecuteScopeAsync(async provider =>
        {
            var application = new Application { Key = key, Name = key, CreatedAtUtc = DateTime.UtcNow };
            await provider.GetRequiredService<IGenericRepository<Application>>().AddAsync(application, default);
            await provider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(default);
            var scope = new OpenIddictScopeDescriptor { Name = key };
            scope.Resources.Add(key);
            await provider.GetRequiredService<IOpenIddictScopeManager>().CreateAsync(scope);
            return application;
        });

    /// <summary>A public client, or a confidential one (also allowed client credentials) when a secret is given.</summary>
    public Task<KeyGateClient> CreateClientAsync(
        Application application, string clientId, string? secret = null, params string[] extraScopes) =>
        ExecuteScopeAsync(async provider =>
        {
            var manager = provider.GetRequiredService<IOpenIddictApplicationManager>();
            var descriptor = new OpenIddictApplicationDescriptor
            {
                ClientId = clientId,
                ClientType = secret is null ? ClientTypes.Public : ClientTypes.Confidential,
                ConsentType = ConsentTypes.Implicit,
                ApplicationType = ApplicationTypes.Web
            };
            descriptor.RedirectUris.Add(new Uri(RedirectUri));
            descriptor.PostLogoutRedirectUris.Add(new Uri(PostLogoutRedirectUri));
            descriptor.Permissions.UnionWith(
            [
                Permissions.Endpoints.Authorization, Permissions.Endpoints.Token, Permissions.Endpoints.EndSession,
                Permissions.GrantTypes.AuthorizationCode, Permissions.GrantTypes.RefreshToken,
                Permissions.ResponseTypes.Code, Permissions.Scopes.Email, Permissions.Scopes.Profile,
                Permissions.Prefixes.Scope + application.Key
            ]);
            descriptor.Permissions.UnionWith(extraScopes.Select(scope => Permissions.Prefixes.Scope + scope));
            if (secret is not null)
            {
                descriptor.Permissions.Add(Permissions.GrantTypes.ClientCredentials);
            }

            var client = new KeyGateClient { ApplicationId = application.Id };
            await manager.PopulateAsync(client, descriptor);
            if (secret is null)
            {
                await manager.CreateAsync(client);
            }
            else
            {
                await manager.CreateAsync(client, secret);
            }

            return client;
        });

    public Task<ApplicationRole> AssignRoleAsync(Application application, KeyGateUser user, string roleName) =>
        ExecuteScopeAsync(async provider =>
        {
            var role = new ApplicationRole
            {
                ApplicationId = application.Id,
                Name = roleName,
                NormalizedName = roleName.ToUpperInvariant()
            };
            await provider.GetRequiredService<IGenericRepository<ApplicationRole>>().AddAsync(role, default);
            await provider.GetRequiredService<IGenericRepository<UserRoleAssignment>>()
                .AddAsync(new UserRoleAssignment { UserId = user.Id, RoleId = role.Id }, default);
            await provider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(default);
            return role;
        });

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && _ownsDatabase)
        {
            _database.Dispose();
        }
    }
}

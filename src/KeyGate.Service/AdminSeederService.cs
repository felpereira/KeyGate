using KeyGate.Core.Entities;
using KeyGate.Core.Exceptions;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using KeyGate.Core.Settings;
using KeyGate.Service.Validators;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace KeyGate.Service;

public class AdminSeederService(
    IAdminDirectory admins,
    UserManager<KeyGateUser> userManager,
    IOpenIddictApplicationManager clientManager,
    IOpenIddictScopeManager scopeManager,
    IGenericRepository<Application> applications,
    IGenericRepository<ApplicationRole> roles,
    IGenericRepository<UserRoleAssignment> assignments,
    IUnitOfWork unitOfWork,
    IOptions<KeyGateOptions> options,
    TimeProvider time) : IAdminSeeder
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if ((await admins.ListActiveAdminIdsAsync(cancellationToken)).Count > 0)
        {
            return;
        }

        ValidateSettings(options.Value);
        try
        {
            await unitOfWork.ExecuteInTransactionAsync(CreateAdministrationAsync, cancellationToken);
        }
        catch (PersistenceException)
        {
            // Another instance starting at the same time may have created everything first.
            if ((await admins.ListActiveAdminIdsAsync(cancellationToken)).Count == 0)
            {
                throw;
            }
        }
    }

    private static void ValidateSettings(KeyGateOptions settings)
    {
        var admin = settings.Seed.Admin;
        Require(admin.Email?.Contains('@') == true, "Admin:Email");
        Require(!string.IsNullOrWhiteSpace(admin.DisplayName), "Admin:DisplayName");
        Require(admin.Password?.Length >= settings.MinimumPasswordLength, "Admin:Password");
        Require(!string.IsNullOrWhiteSpace(settings.Seed.Client.ClientId), "Client:ClientId");
        Require(
            settings.Seed.Client.RedirectUris.Length > 0
                && settings.Seed.Client.RedirectUris.All(
                    uri => RedirectUriRules.IsAcceptable(uri, ApplicationTypes.Native)),
            "Client:RedirectUris");
    }

    private static void Require(bool isValid, string key)
    {
        if (!isValid)
        {
            throw new InvalidOperationException(
                $"There is no administrator and the setting KeyGate:Seed:{key} is missing or invalid.");
        }
    }

    private async Task CreateAdministrationAsync(CancellationToken cancellationToken)
    {
        // Checked again here: another instance may have committed since the first look.
        if ((await admins.ListActiveAdminIdsAsync(cancellationToken)).Count > 0)
        {
            return;
        }

        var keyGate = await EnsureApplicationAsync(cancellationToken);
        var role = await EnsureAdminRoleAsync(keyGate, cancellationToken);
        var user = await CreateAdminAsync();
        await assignments.AddAsync(
            new UserRoleAssignment { UserId = user.Id, RoleId = role.Id }, cancellationToken);
        await EnsureClientAsync(keyGate, cancellationToken);
    }

    private async Task<Application> EnsureApplicationAsync(CancellationToken cancellationToken)
    {
        var existing = await applications.FetchFirstAsync(
            application => application.Key == Application.ReservedKey, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var keyGate = new Application
        {
            Key = Application.ReservedKey,
            Name = "KeyGate",
            CreatedAtUtc = time.GetUtcNow().UtcDateTime
        };
        await applications.AddAsync(keyGate, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var scope = new OpenIddictScopeDescriptor { Name = keyGate.Key };
        scope.Resources.Add(keyGate.Key);
        await scopeManager.CreateAsync(scope, cancellationToken);
        return keyGate;
    }

    private async Task<ApplicationRole> EnsureAdminRoleAsync(Application keyGate, CancellationToken cancellationToken)
    {
        var existing = await roles.FetchFirstAsync(
            role => role.ApplicationId == keyGate.Id && role.Name == Application.AdminRoleName, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var admin = new ApplicationRole
        {
            ApplicationId = keyGate.Id,
            Name = Application.AdminRoleName,
            NormalizedName = Application.AdminRoleName.ToUpperInvariant()
        };
        await roles.AddAsync(admin, cancellationToken);
        return admin;
    }

    private async Task<KeyGateUser> CreateAdminAsync()
    {
        var settings = options.Value.Seed.Admin;
        if (await userManager.FindByEmailAsync(settings.Email!) is not null)
        {
            throw new InvalidOperationException(
                "KeyGate:Seed:Admin:Email belongs to an existing user, whose password is never overwritten.");
        }

        var user = new KeyGateUser
        {
            UserName = settings.Email,
            Email = settings.Email,
            DisplayName = settings.DisplayName!,
            MustChangePassword = true
        };
        var result = await userManager.CreateAsync(user, settings.Password!);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(
                "KeyGate:Seed:Admin was refused: " + string.Join(' ', result.Errors.Select(error => error.Code)));
    }

    private async Task EnsureClientAsync(Application keyGate, CancellationToken cancellationToken)
    {
        var settings = options.Value.Seed.Client;
        if (await clientManager.FindByClientIdAsync(settings.ClientId, cancellationToken) is not null)
        {
            return;
        }

        var descriptor = new OpenIddictApplicationDescriptor();
        descriptor.ApplyShape(new ClientShape(
            settings.ClientId,
            "KeyGate administration",
            IsConfidential: false,
            IsNative: settings.RedirectUris.Any(uri => new Uri(uri).Scheme != Uri.UriSchemeHttps),
            [GrantTypes.AuthorizationCode, GrantTypes.RefreshToken],
            settings.RedirectUris,
            [],
            [keyGate.Key]));
        var client = new KeyGateClient { ApplicationId = keyGate.Id };
        await clientManager.PopulateAsync(client, descriptor, cancellationToken);
        await clientManager.CreateAsync(client, cancellationToken);
    }
}

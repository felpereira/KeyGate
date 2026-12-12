using FluentValidation;
using KeyGate.Core.Dtos;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace KeyGate.Service.Validators;

internal sealed class ClientDefinitionValidator : AbstractValidator<ClientDefinition>
{
    private static readonly string[] Flows =
        [GrantTypes.AuthorizationCode, GrantTypes.RefreshToken, GrantTypes.ClientCredentials];

    public ClientDefinitionValidator()
    {
        RuleFor(client => client.ClientId).NotEmpty().Length(3, 100)
            .Matches(@"^[A-Za-z0-9._-]+\z").WithMessage("Use letters, digits, dots, hyphens and underscores.")
            // A service token's subject is its client id, which must never read as a user id.
            .Must(clientId => !Guid.TryParse(clientId, out _)).WithMessage("A client id cannot be a GUID.");
        RuleFor(client => client.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(client => client.Type).Must(type => type is ClientTypes.Public or ClientTypes.Confidential)
            .WithMessage("Use public or confidential.");
        RuleFor(client => client.ApplicationType)
            .Must(type => type is ApplicationTypes.Web or ApplicationTypes.Native)
            .WithMessage("Use web or native.");

        RuleFor(client => client.Flows).NotEmpty();
        RuleForEach(client => client.Flows).Must(flow => Flows.Contains(flow)).WithMessage("Unknown flow.");
        RuleFor(client => client.Flows)
            .Must((client, flows) => client.Type != ClientTypes.Public || !Has(flows, GrantTypes.ClientCredentials))
            .WithMessage("A public client cannot use client credentials.")
            .Must(flows => !Has(flows, GrantTypes.RefreshToken) || Has(flows, GrantTypes.AuthorizationCode))
            .WithMessage("Refresh tokens require the authorization code flow.");

        RuleFor(client => client.RedirectUris).NotEmpty()
            .When(client => Has(client.Flows, GrantTypes.AuthorizationCode));
        RuleForEach(client => client.RedirectUris)
            .Must((client, uri) => RedirectUriRules.IsAcceptable(uri, client.ApplicationType)).WithMessage("This URI is not allowed.");
        RuleForEach(client => client.PostLogoutRedirectUris)
            .Must((client, uri) => RedirectUriRules.IsAcceptable(uri, client.ApplicationType)).WithMessage("This URI is not allowed.");

        RuleFor(client => client.GrantedApplicationKeys).Empty()
            .When(client => !Has(client.Flows, GrantTypes.ClientCredentials))
            .WithMessage("Only a client credentials client can be granted other applications.");
    }

    private static bool Has(IReadOnlyList<string>? flows, string flow) => flows?.Contains(flow) == true;
}

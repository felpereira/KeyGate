using FluentValidation;
using KeyGate.Core.Dtos;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace KeyGate.Service.Validators;

internal sealed class CreateApplicationValidator : AbstractValidator<CreateApplicationRequest>
{
    // An application key becomes a scope, so it cannot take the name of a standard one.
    private static readonly string[] ReservedScopes = [Scopes.OpenId, Scopes.Profile, Scopes.Email, "roles"];

    public CreateApplicationValidator()
    {
        RuleFor(request => request.Key).NotEmpty().Length(3, 50)
            .Matches(@"^[a-z0-9-]+\z").WithMessage("Use lowercase letters, digits and hyphens.")
            .Must(key => !ReservedScopes.Contains(key)).WithMessage("This key is reserved.");
        RuleFor(request => request.Name).NotEmpty().MaximumLength(200);
    }
}

internal sealed class UpdateApplicationValidator : AbstractValidator<UpdateApplicationRequest>
{
    public UpdateApplicationValidator() => RuleFor(request => request.Name).NotEmpty().MaximumLength(200);
}

internal sealed class CreateRoleValidator : AbstractValidator<CreateRoleRequest>
{
    public CreateRoleValidator() => RuleFor(request => request.Name).NotEmpty().MaximumLength(100);
}

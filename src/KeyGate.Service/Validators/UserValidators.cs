using FluentValidation;
using KeyGate.Core.Dtos;
using KeyGate.Core.Settings;
using Microsoft.Extensions.Options;

namespace KeyGate.Service.Validators;

internal static class UserRules
{
    public static IRuleBuilderOptions<T, string?> ApplyEmailRules<T>(this IRuleBuilder<T, string?> rule) =>
        rule.NotEmpty().MaximumLength(256).EmailAddress()
            .Must(email => email?.Any(character => char.IsWhiteSpace(character) || char.IsControl(character)) != true)
            .WithMessage("An e-mail address cannot contain spaces or line breaks.");

    public static IRuleBuilderOptions<T, string?> ApplyDisplayNameRules<T>(this IRuleBuilder<T, string?> rule) =>
        rule.NotEmpty().MaximumLength(200);
}

internal sealed class CreateUserValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserValidator(IOptions<KeyGateOptions> options)
    {
        RuleFor(request => request.Email).ApplyEmailRules();
        RuleFor(request => request.DisplayName).ApplyDisplayNameRules();
        RuleFor(request => request.TemporaryPassword).NotEmpty().MinimumLength(options.Value.MinimumPasswordLength);
    }
}

internal sealed class ResetPasswordValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordValidator(IOptions<KeyGateOptions> options) =>
        RuleFor(request => request.TemporaryPassword).NotEmpty().MinimumLength(options.Value.MinimumPasswordLength);
}

internal sealed class UpdateUserValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserValidator()
    {
        RuleFor(request => request.Email).ApplyEmailRules();
        RuleFor(request => request.DisplayName).ApplyDisplayNameRules();
    }
}

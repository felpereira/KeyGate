using FluentValidation;
using FluentValidation.Results;
using KeyGate.Core.Exceptions;
using Microsoft.AspNetCore.Identity;

namespace KeyGate.Service;

internal static class IdentityResults
{
    /// <summary>Turns what Identity refused into the same validation failure the validators raise.</summary>
    public static void ThrowIfFailed(this IdentityResult result)
    {
        if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
        {
            throw new ConflictException("The data was changed by another operation. Try again.");
        }

        if (!result.Succeeded)
        {
            throw new ValidationException(
                result.Errors.Select(error => new ValidationFailure(error.Code, error.Description)));
        }
    }
}

using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Identity;

namespace KeyGate.Service;

internal static class IdentityResults
{
    /// <summary>Turns what Identity refused into the same validation failure the validators raise.</summary>
    public static void ThrowIfFailed(this IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new ValidationException(
                result.Errors.Select(error => new ValidationFailure(error.Code, error.Description)));
        }
    }
}

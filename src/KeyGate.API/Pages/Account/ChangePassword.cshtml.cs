using System.Security.Claims;
using KeyGate.API.Controllers.Connect;
using KeyGate.API.Modules;
using KeyGate.Core.Entities;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace KeyGate.API.Pages.Account;

public class ChangePasswordModel(
    ISignInService signIn,
    SignInManager<KeyGateUser> sessions,
    TimeProvider time) : PageModel
{
    [BindProperty]
    public string? NewPassword { get; set; }

    [BindProperty]
    public string? Confirmation { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var temporary = await HttpContext.AuthenticateAsync(IdentityRegistration.PasswordChangeScheme);
        return temporary.Succeeded ? Page() : RestartSignIn();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var temporary = await HttpContext.AuthenticateAsync(IdentityRegistration.PasswordChangeScheme);
        if (!temporary.Succeeded)
        {
            return RestartSignIn();
        }

        var outcome = await signIn.ChangeTemporaryPasswordAsync(
            new PasswordChangeRequest(
                Guid.Parse(temporary.Principal.FindFirstValue(ClaimTypes.NameIdentifier)!),
                temporary.Principal.FindFirstValue(TokenClaims.SecurityStamp)!,
                NewPassword ?? "",
                Confirmation ?? ""),
            cancellationToken);
        if (outcome.Status == PasswordChangeStatus.Rejected)
        {
            ErrorMessage = outcome.Reason;
            return Page();
        }

        await HttpContext.SignOutAsync(IdentityRegistration.PasswordChangeScheme);
        if (outcome.Status == PasswordChangeStatus.Expired)
        {
            return RestartSignIn();
        }

        await sessions.SignInAsync(outcome.User!, SessionProperties.CreateProperties(time.GetUtcNow()));
        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/");
    }

    private RedirectToPageResult RestartSignIn() => RedirectToPage("/Account/Login", new { returnUrl = ReturnUrl });
}

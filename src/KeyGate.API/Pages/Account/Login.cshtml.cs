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

public class LoginModel(
    ISignInService signIn,
    SignInManager<KeyGateUser> sessions,
    TimeProvider time) : PageModel
{
    [BindProperty]
    public string? Email { get; set; }

    [BindProperty]
    public string? Password { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public string? ErrorMessage { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var outcome = await signIn.CheckCredentialsAsync(Email ?? "", Password ?? "", cancellationToken);
        if (outcome.Status == SignInStatus.PasswordChangeRequired)
        {
            return await StartPasswordChangeAsync(outcome.User!);
        }

        if (outcome.Status != SignInStatus.Succeeded)
        {
            ErrorMessage = "E-mail ou senha inválidos.";
            return Page();
        }

        await sessions.SignInAsync(outcome.User!, SessionProperties.CreateProperties(time.GetUtcNow()));
        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/");
    }

    private async Task<IActionResult> StartPasswordChangeAsync(KeyGateUser user)
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(TokenClaims.SecurityStamp, user.SecurityStamp!)
            ],
            IdentityRegistration.PasswordChangeScheme);
        await HttpContext.SignInAsync(IdentityRegistration.PasswordChangeScheme, new ClaimsPrincipal(identity));
        return RedirectToPage("/Account/ChangePassword", new { returnUrl = ReturnUrl });
    }
}

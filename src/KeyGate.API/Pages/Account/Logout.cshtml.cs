using Microsoft.AspNetCore.Mvc.RazorPages;

namespace KeyGate.API.Pages.Account;

/// <summary>Asks before ending a session that the logout request did not prove to own.</summary>
public class LogoutModel : PageModel
{
    private static readonly string[] Forwarded =
        ["id_token_hint", "client_id", "post_logout_redirect_uri", "state"];

    public IReadOnlyDictionary<string, string> Parameters { get; private set; } = new Dictionary<string, string>();

    public void OnGet() =>
        Parameters = Request.Query
            .Where(parameter => Forwarded.Contains(parameter.Key))
            .ToDictionary(parameter => parameter.Key, parameter => parameter.Value.ToString());
}

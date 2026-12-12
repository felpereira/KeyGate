using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace KeyGate.API.Pages;

/// <summary>Shown when a page fails. A failed POST is re-executed here, so no antiforgery token is checked.</summary>
[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    public string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    public void OnGet()
    {
    }

    public void OnPost()
    {
    }
}

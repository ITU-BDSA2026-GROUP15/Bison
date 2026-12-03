using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Bison.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bison.Web.Pages;

// Kræver login, for at man kan se siden.
[Authorize]
public class AboutMeModel : PageModel
{
    private readonly IObservationService _service;

    public AboutMeModel(IObservationService service)
    {
        _service = service;
    }

    // Razor Pages læser værdierne fra formularen.


    public void OnGet()
    {
        // Hent forfatteren fra den indloggede bruger.
        var authorName = User.Identity?.Name;

        var email = User.FindFirstValue(ClaimTypes.Email) ?? "";

    }
}

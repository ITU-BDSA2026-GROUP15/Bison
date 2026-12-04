using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bison.Web.Pages;

// Bekræftelsessiden for "Forget me!". Kræver login, ligesom AboutMe.
[Authorize]
public class ForgetMeModel : PageModel
{
    // Brugerens valg i formularen. [BindProperty] gør, at værdien fra POST bindes hertil.
    // Standard er false: opgaven siger, at observationerne slettes, "unless selected otherwise".
    [BindProperty]
    public bool KeepObservations { get; set; }

    public void OnGet()
    {
    }

    // OnPost (selve anonymiseringen, sletning af login og log ud) kommer i trin 5.
}

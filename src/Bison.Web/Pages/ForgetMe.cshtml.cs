using Bison.Infrastructure.Data;
using Bison.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bison.Web.Pages;

// Bekræftelsessiden for "Forget me!". Kræver login, ligesom AboutMe.
[Authorize]
public class ForgetMeModel : PageModel
{
    private readonly IUserActivityService _activity;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    // Brugerens valg i formularen. [BindProperty] gør, at værdien fra POST bindes hertil.
    // Standard er false: opgaven siger, at observationerne slettes, "unless selected otherwise".
    [BindProperty]
    public bool KeepObservations { get; set; }

    public ForgetMeModel(
        IUserActivityService activity,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _activity = activity;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Finder login-brugeren (ApplicationUser) ud fra cookien.
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            // Brugeren findes ikke længere (fx allerede slettet): log ud for en sikkerheds skyld.
            await _signInManager.SignOutAsync();
            return RedirectToPage("/Public");
        }

        // 1) Anonymiser forfatteren (navn, e-mail, comments, proposals og evt. observationer).
        //    Author er koblet til login-brugeren via id (Author.UserId), så en anden bruger med samme navn ikke rammes.
        _activity.ForgetUser(user.Id, KeepObservations);

        // 2) Slet login-brugeren. Cascade delete fjerner også likes, roller og eksterne logins (fx GitHub).
        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return Page();
        }

        // 3) Log ud, så login-cookien fjernes, og send brugeren til forsiden.
        await _signInManager.SignOutAsync();
        return RedirectToPage("/Public");
    }
}

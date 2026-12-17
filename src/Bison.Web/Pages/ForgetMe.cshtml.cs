using Bison.Infrastructure.Data;
using Bison.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bison.Web.Pages;

// The confirmation page for "Forget me!". Requires login, just like AboutMe.
[Authorize]
public class ForgetMeModel : PageModel
{
    private readonly IUserActivityService _activity;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;

    // The user's choice in the form. [BindProperty] makes the value from the POST bind to this.
    // Default is false: the assignment says the observations are deleted "unless selected otherwise".
    [BindProperty]
    public bool KeepObservations { get; set; }

    public ForgetMeModel(
        IUserActivityService activity,
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager)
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
        // Finds the login user (IdentityUser) from the cookie.
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            // The user no longer exists (e.g. already deleted): log out to be safe.
            await _signInManager.SignOutAsync();
            return RedirectToPage("/Public");
        }

        // 1) Anonymize the author (name, e-mail, comments, proposals and possibly observations).
        //    Author is linked to the login user via the name, like the rest of the app.
        _activity.ForgetUser(user.Email ?? "", KeepObservations);

        // 2) Delete the login user. Cascade delete also removes likes, roles and external logins (e.g. GitHub).
        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return Page();
        }

        // 3) Log out so the login cookie is removed, and send the user to the front page.
        await _signInManager.SignOutAsync();
        return RedirectToPage("/Public");
    }
}

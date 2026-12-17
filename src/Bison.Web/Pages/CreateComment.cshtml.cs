using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Bison.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bison.Web.Pages;

// Requires login, also if someone sends a POST directly to the page.
[Authorize]
public class CreateCommentModel : PageModel
{
    private readonly IObservationService _service;

    public CreateCommentModel(IObservationService service)
    {
        _service = service;
    }

    // Razor Pages reads the values from the form.
    [BindProperty]
    [Required(ErrorMessage = "Write your comment.")]
    public string Text { get; set; } = "";

    [BindProperty]
    [Range(1, int.MaxValue, ErrorMessage = "Choose an observation.")]
    public int ObservationId { get; set; }


    public IActionResult OnPost()
    {
        // Get the author from the logged-in user.
        var authorName = User.Identity?.Name;

        if (string.IsNullOrWhiteSpace(authorName))
            return Forbid();

        if (!ModelState.IsValid)
            return ShowForm();

        var email = User.FindFirstValue(ClaimTypes.Email) ?? "";

        if (!_service.TryCreateComment(authorName, email, Text, ObservationId))
        {
            ModelState.AddModelError(
                string.Empty, "Enter a comment and choose a valid observation to comment on.");

            return ShowForm();
        }

        // Show the user's overview after saving.
        return RedirectToPage("/ObservationDetails", new { id = ObservationId });
    }

    private PageResult ShowForm()
    {
        // Load the list again so the user can correct the form.
        //Comments = _service.GetComments(ObservationId);
        return Page();
    }
}

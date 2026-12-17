using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Bison.Core.Models;
using Bison.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bison.Web.Pages;

// Requires login, also if someone sends a POST directly to the page.
[Authorize]
public class CreateObservationModel : PageModel
{
    private readonly IObservationService _service;
    private readonly IPictureStorage _pictureStorage;

    public CreateObservationModel(IObservationService service,  IPictureStorage pictureStorage)
    {
        _service = service;
        _pictureStorage = pictureStorage;
    }

    // Razor Pages reads the values from the form.
    [BindProperty]
    [Required(ErrorMessage = "Write what you observed.")]
    public string Text { get; set; } = "";

    [BindProperty]
    [Range(1, int.MaxValue, ErrorMessage = "Choose a taxon.")]
    public int TaxonId { get; set; }

    [BindProperty]
    public IFormFile? Picture { get; set; }

    // The Creative Commons license the user has chosen for the picture.
    [BindProperty]
    public string? License { get; set; }

    public IReadOnlyList<Taxon> Taxons { get; private set; } =
        Array.Empty<Taxon>();

    public void OnGet()
    {
        Taxons = _service.GetTaxons();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Get the author from the logged-in user.
        var authorName = User.Identity?.Name;

        if (string.IsNullOrWhiteSpace(authorName))
            return Forbid();

        if (!ModelState.IsValid)
            return ShowForm();

        var email = User.FindFirstValue(ClaimTypes.Email) ?? "";

        string? pictureUrl = null;
        string? license = null;

        if (Picture != null)
        {
            if (!_pictureStorage.IsValid(Picture))
            {
                ModelState.AddModelError(nameof(Picture), "The picture must be JPEG, PNG, WebP or HEIC and at most 5 MB");
                return ShowForm();
            }

            if (string.IsNullOrWhiteSpace(License))
            {
                ModelState.AddModelError(nameof(License), "Choose a license for the picture.");
                return ShowForm();
            }

            license = License;
            pictureUrl = await _pictureStorage.SaveAsync(Picture);
        }

        if (!_service.TryCreateObservation(authorName, email, Text, TaxonId, pictureUrl, license))
        {
            ModelState.AddModelError(
                string.Empty, "Enter an observation and choose a valid taxon.");

            return ShowForm();
        }

        // Show the user's overview after saving.
        return RedirectToPage("/UserTimeline", new { author = authorName });
    }

    private PageResult ShowForm()
    {
        // Load the list again so the user can correct the form.
        Taxons = _service.GetTaxons();
        return Page();
    }
}

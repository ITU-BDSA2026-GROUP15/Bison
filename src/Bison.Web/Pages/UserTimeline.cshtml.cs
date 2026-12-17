using Bison.Core.Models;
using Bison.Core.ModelsDTO;
using Bison.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bison.Web.Pages;

public class UserTimelineModel : PageModel
{
    private readonly IObservationService _service;

    public List<ObservationDto> Observations { get; set; } = new();

    // Indicates whether the logged-in user is viewing their own overview.
    public bool IsOwnTimeline { get; private set; }

    // Contains the options for the observation form.
    public IReadOnlyList<Taxon> Taxons { get; private set; } =
        Array.Empty<Taxon>();

    public UserTimelineModel(IObservationService service)
    {
        _service = service;
    }
    //[FromQuery] reads page from the URL, starting at 1.
    public IActionResult OnGet(string author, [FromQuery]int page = 1)
    {
        Observations = _service.GetObservationsFromAuthor(author, Math.Max(1,page));

        // Compare the login name with the author in the URL.
        IsOwnTimeline = User.Identity?.IsAuthenticated == true &&
            string.Equals(User.Identity.Name, author, StringComparison.Ordinal);

        // Only load taxons when the form is to be shown on the user's own overview.
        if (IsOwnTimeline)
        {
            Taxons = _service.GetTaxons();
        }



        return Page();
    }
}

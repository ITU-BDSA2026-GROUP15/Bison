using System.Security.Claims;
using Bison.Core.Models;
using Bison.Core.ModelsDTO;
using Bison.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bison.Web.Pages;

// Tidslinjen for én forfatter. Har to URL'er:
//   /obs/{authorId}  - en bestemt forfatters observationer (id'et afslører ingen personlige data).
//   /obs/me          - den indloggede brugers egne observationer (sat op i Program.cs).
public class UserTimelineModel : PageModel
{
    private readonly IObservationService _service;

    public List<ObservationDto> Observations { get; set; } = new();

    // Angiver, om den indloggede bruger ser sin egen oversigt.
    public bool IsOwnTimeline { get; private set; }

    // Forfatterens visningsnavn til overskriften. Tom, hvis forfatteren ingen observationer har.
    public string AuthorName { get; private set; } = "";

    // Indeholder valgmulighederne til observationsformularen.
    public IReadOnlyList<Taxon> Taxons { get; private set; } =
        Array.Empty<Taxon>();

    public UserTimelineModel(IObservationService service)
    {
        _service = service;
    }

    //[FromQuery] læser page fra URL'en, fra starten på 1.
    public IActionResult OnGet(int? authorId, [FromQuery]int page = 1)
    {
        // Den indloggede brugers egen forfatter (null, hvis ikke logget ind eller ingen posts endnu).
        int? ownAuthorId = null;
        if (User.Identity?.IsAuthenticated == true)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            ownAuthorId = _service.GetAuthorIdByUserId(userId);
        }

        if (authorId is null)
        {
            // /obs/me kræver login. Challenge sender brugeren til login-siden.
            if (User.Identity?.IsAuthenticated != true)
                return Challenge();

            IsOwnTimeline = true;
            authorId = ownAuthorId;
        }
        else
        {
            IsOwnTimeline = authorId == ownAuthorId;
        }

        // En ny bruger uden posts har endnu ingen forfatter og dermed ingen observationer.
        if (authorId is not null)
        {
            Observations = _service.GetObservationsFromAuthor(authorId.Value, Math.Max(1, page));
        }

        AuthorName = Observations.FirstOrDefault()?.AuthorName ?? "";

        // Hent kun taxoner, når formularen skal vises på brugerens egen oversigt.
        if (IsOwnTimeline)
        {
            Taxons = _service.GetTaxons();
        }

        return Page();
    }
}

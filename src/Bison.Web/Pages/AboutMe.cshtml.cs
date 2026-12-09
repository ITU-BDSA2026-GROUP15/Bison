using System.Security.Claims;
using Bison.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Bison.Core.ModelsDTO;

namespace Bison.Web.Pages;

// Kræver login, for at man kan se siden.
[Authorize]
public class AboutMeModel : PageModel
{
    private readonly IUserActivityService _activity;

    public List<ObservationDto> Observations { get; set; } = new();

    public List<CommentDto> Comments { get; set; } = new();

    public List<ProposalDto> Proposals { get; set; } = new();

    public string Name {get; set;} = "";

    public string Email {get; set;} = "";

    public AboutMeModel(IUserActivityService activity)
    {
        _activity = activity;
    }

    public IActionResult OnGet()
    {
        //name is not guarenteed unique, and therefore we need to use userId
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
       
        if (!int.TryParse(userId, out var authorId))
            {
                _logger.LogError("Authenticated user without valid NameIdentifier claim");
                return Forbid();
            }

        // Hent forfatteren fra den indloggede bruger.
        Name = User.Identity?.Name ?? "";

        Email = User.FindFirstValue(ClaimTypes.Email) ?? "";

        Observations = _activity.GetObservationsFromAuthor(Name);
        Comments = _activity.GetCommentsFromAuthor(Name);
        Proposals = _activity.GetProposalsFromAuthor(Name);

        return page;
    }
}

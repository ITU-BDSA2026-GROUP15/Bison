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

    public void OnGet()
    {
        // Hent forfatteren fra den indloggede bruger.
        Name = User.Identity?.Name ?? "";

        Email = User.FindFirstValue(ClaimTypes.Email) ?? "";

        // Brugerens data findes via login-id (ApplicationUser.Id) og ikke via navnet.
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

        Observations = _activity.GetObservationsFromAuthor(userId);
        Comments = _activity.GetCommentsFromAuthor(userId);
        Proposals = _activity.GetProposalsFromAuthor(userId);
    }
}

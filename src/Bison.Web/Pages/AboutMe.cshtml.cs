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
    Name = User.Identity?.Name ?? "";
    Email = User.FindFirstValue(ClaimTypes.Email) ?? "";

    if (string.IsNullOrEmpty(Email))
        return Forbid();

    Observations = _activity.GetObservationsByEmail(Email);
    Comments = _activity.GetCommentsByEmail(Email);
    Proposals = _activity.GetProposalsByEmail(Email);

    return Page();
}
}

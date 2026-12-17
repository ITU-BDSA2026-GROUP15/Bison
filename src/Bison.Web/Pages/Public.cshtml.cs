using Bison.Core.Models;
using Bison.Core.ModelsDTO;
using Bison.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using System.Reflection.Metadata;
using System.Threading.Channels;
//using Bison.Application.Interfaces; does not work for the implementation for the async


namespace Bison.Web.Pages;
/*
the class Public has
- a IObservationService_service readonly - meaning the interface of the observation for/from the server.
- the PublicModel(IObservationService service) takes a Service

all of this is made for the pagemodel, how it should look
*/

public class PublicModel : PageModel
{
    private readonly IObservationService _service;

    private readonly IFilterService _filterService;
    public List<ObservationDto> Observations { get; set; } = new();

    //likeStatuses Contains the number of likes and the user's like status for each observation with likes.
    // The lookup uses the observation's ID as the key.
    
    public int CurrentPage {get; set;} = 1;
    public int? CurrentTaxonId {get; set;}

    // The taxons the user can choose in the form.
    public IReadOnlyList<Taxon> Taxons { get; private set; } =
        Array.Empty<Taxon>();

    public PublicModel(IObservationService service, IFilterService filterService)
    {
        _service = service;
        _filterService = filterService;
        
    }


    //The Razor page for reading the page number from the URL and passing it on.
    //[FromQuery] reads page from the URL,
    public async Task<IActionResult> OnGet([FromQuery] int page=1, [FromQuery] int? taxonId = null, [FromQuery] string sortOrder = "date")
    {
        CurrentPage = Math.Max(1, page);
        CurrentTaxonId = taxonId;
        sortOrder = sortOrder.ToLower() == "popularity" ? "popularity" : "date";

        Observations = taxonId.HasValue
            ? _filterService.GetObservationsFromTaxon(taxonId.Value, CurrentPage, sortOrder).ToList()
            : _service.GetObservations(CurrentPage, sortOrder);

        // Load the taxons for the form's dropdown if the user is logged in.
        // Visitors are not shown the form, so for them the list stays empty.
        if (User.Identity?.IsAuthenticated == true)
        {
            Taxons = _service.GetTaxons();
        }
        // Get the user's ID from the login session. For a guest the value is null.
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        
        await _service.AddLikeStatusesAsync(Observations, currentUserId);

        return Page();
    }

    // Called when the form with asp-page-handler="Like" is submitted.
    // isLiked is the desired state: true for Like, false for Unlike.
   public async Task<IActionResult> OnPostLikeAsync (int observationId, bool isLiked, int currentPage=1, int? taxonId=null ){
        
        // Get the user's ID from the current login session.
        // That way the user can only change their own like.
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Enforce login on the server, also if someone sends a POST directly.
        if(User.Identity?.IsAuthenticated != true||userId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        // Wait for the service to have saved or removed the like in the database.
        var success = await _service.SetLikeAsync(
            observationId, userId, isLiked);


        // The service returns false if the observation does not exist.
        if (!success)
        {
            return NotFound();
        }

        // Go back to the same page in the list. The page number must be at least 1.
        var url = $"{Url.Content("~/obs")}?page={Math.Max(1, currentPage)}";


        // Keep the chosen taxon filter if the user had an active filter.
        if (taxonId.HasValue)
        {
        url += $"&taxonId={taxonId.Value}";
        }

        // The browser loads the list again with GET, so the counter is updated.
        // A reload therefore does not repeat the POST request.
        return LocalRedirect(url);

    }
}

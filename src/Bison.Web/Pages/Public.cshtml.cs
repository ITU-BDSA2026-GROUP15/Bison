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

    //likeStatuses Indeholder antal likes og brugerens like-status for hver observation med likes.
    // Opslaget bruger observationens ID som nøgle.
    
    public int CurrentPage {get; set;} = 1;
    public int? CurrentTaxonId {get; set;}

    // Taxonerne, som brugeren kan vælge i formularen.
    public IReadOnlyList<Taxon> Taxons { get; private set; } =
        Array.Empty<Taxon>();

    public PublicModel(IObservationService service, IFilterService filterService)
    {
        _service = service;
        _filterService = filterService;
        
    }


    //Razor-siden til at læse sidetallet fra URL’en og sende det videre.
    //[FromQuery] læser page fra URL’en,
    public async Task<IActionResult> OnGet([FromQuery] int page=1, [FromQuery] int? taxonId = null, [FromQuery] string sortOrder = "date")
    {
        CurrentPage = Math.Max(1, page);
        CurrentTaxonId = taxonId;
        sortOrder = sortOrder.ToLower() == "popularity" ? "popularity" : "date";

        Observations = taxonId.HasValue
            ? _filterService.GetObservationsFromTaxon(taxonId.Value, CurrentPage, sortOrder).ToList()
            : _service.GetObservations(CurrentPage, sortOrder);

        // Hent taxonerne til formularens dropdown, hvis brugeren er logget ind.
        // Besøgende får ikke vist formularen, så for dem forbliver listen tom.
        if (User.Identity?.IsAuthenticated == true)
        {
            Taxons = _service.GetTaxons();
        }
        // Hent brugerens ID fra login-sessionen. For en gæst er værdien null.
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        
        await _service.AddLikeStatusesAsync(Observations, currentUserId);

        return Page();
    }

    // Kaldes, når formularen med asp-page-handler="Like" sendes.
    // isLiked er den ønskede tilstand: true for Like, false for Unlike.
   public async Task<IActionResult> OnPostLikeAsync (int observationId, bool isLiked, int currentPage=1, int? taxonId=null ){
        
        // Hent brugerens ID fra den aktuelle login-session.
        // Så kan brugeren kun ændre sit eget like.
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Håndhæv login på serveren, også hvis nogen sender en POST direkte.
        if(User.Identity?.IsAuthenticated != true||userId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        // Vent på, at servicen har gemt eller fjernet liket i databasen.
        var success = await _service.SetLikeAsync(
            observationId, userId, isLiked);


        // Servicen returnerer false, hvis observationen ikke findes.
        if (!success)
        {
            return NotFound();
        }

        // Gå tilbage til samme side i listen. Sidetallet skal mindst være 1.
        var url = $"{Url.Content("~/obs")}?page={Math.Max(1, currentPage)}";


        // Behold det valgte taxonfilter, hvis brugeren havde et aktivt filter.
        if (taxonId.HasValue)
        {
        url += $"&taxonId={taxonId.Value}";
        }

        // Browseren henter listen igen med GET, så tælleren opdateres.
        // En genindlæsning gentager dermed ikke POST-kaldet.
        return LocalRedirect(url);

    }
}

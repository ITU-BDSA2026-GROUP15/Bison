using System.Net;
using System.Linq;
using Bison.Infrastructure.Repositories;
using Bison.Core.Models;
using Bison.Core.ModelsDTO;

// Indeholder de oplysninger om en observation, som vises på siden.
//translates between Repo and ObservationViewModel
public record ObservationViewModel(string Author, string Message, string Timestamp, string? PictureUrl = null, string? License = null);


public interface IObservationService
{
    // Henter en side med observationer. Standard er side 1

    List<ObservationDto> GetObservations (
        int page = 1,
    string sortOrder = "date");

    // Henter en side med observationer fra en bestemt forfatter (Author.AuthorId).
    List<ObservationDto> GetObservationsFromAuthor(
        int authorId, int page = 1);

    // Finder AuthorId for login-brugeren (ApplicationUser.Id). Null, hvis brugeren ikke har skrevet noget endnu.
    int? GetAuthorIdByUserId(string userId);



    ObservationDto? GetObservationDetails (
        int id);

    List<ProposalDto> GetProposals (int id, int page =1);

    List<CommentDto> GetComments (int id, int page =1);
    
    List<ObservationDto> GetFavouriteObservations(string userId);
    IReadOnlyList<Taxon> GetTaxons();

    // Forsøger at gemme en observation for den indloggede bruger (userId = ApplicationUser.Id).
    // authorName er det navn, der vises; forfatteren findes via userId og ikke via navnet.
    // E-mailen bruges, hvis forfatteren skal oprettes.
    // taxonId identificerer det taxon, brugeren har valgt.
    // Returnerer true, når observationen er gemt, og false,
    // hvis forfatternavnet eller teksten mangler, taxonet ikke findes,
    // eller der er et billede uden licens.
    bool TryCreateObservation(
        string userId, string authorName, string email, string text, int taxonId,  string? pictureUrl, string? license);

    bool TryCreateComment(
        string userId, string authorName, string email, string text, int observationID);

    bool TryCreateProposal(
        string userId, string authorName, string email, string text, int observationId, int taxonId);

    Task AddLikeStatusesAsync(
        List<ObservationDto> observations,
        string? currentUserId);

     Task<bool> SetLikeAsync(
        int observationId,
        string userId,
        bool isLiked);
}

public class ObservationService : IObservationService
{
    
    private readonly IPostRepository _repo;

    
    public ObservationService(IPostRepository repo)
    {
        _repo = repo;
    }

    public List<ObservationDto> GetObservations(int page = 1, string sortOrder = "date")
    
        // Sender sidetallet videre til databasekoden.
        => _repo.GetObservations(page,sortOrder).ToList();
    

  public List<ObservationDto> GetObservationsFromAuthor(int authorId, int page=1)
        => _repo.GetObservationsByAuthor(authorId, page).ToList();

  public int? GetAuthorIdByUserId(string userId)
        => _repo.GetAuthorByUserId(userId)?.AuthorId;
    
// now the getObservationDetails have and the entity -> viewModel conversion
       public ObservationDto? GetObservationDetails (int id)
    
      => _repo.GetObservationDetails(id);

    

     public List<ProposalDto> GetProposals (int id, int page = 1)

        => _repo.GetProposals(id).ToList();


     public List<CommentDto> GetComments (int id, int page = 1)

        => _repo.GetComments(id).ToList();

    
    public List<ObservationDto> GetFavouriteObservations(string userId)
        => _repo.GetFavouriteObservations(userId).ToList();
        
    public IReadOnlyList<Taxon> GetTaxons()
    {
        return _repo.GetTaxons();
    }


    public async Task AddLikeStatusesAsync(
    List<ObservationDto> observations,
    string? currentUserId)
{
    var observationIds = observations
        .Select(observation => observation.Id)
        .ToArray();

    var likeStatuses = await _repo.GetLikeStatusesAsync(
        observationIds, currentUserId);

    foreach (var observation in observations)
    {
        observation.LikeCount = 0;
        observation.IsLikedByCurrentUser = false;

        if (likeStatuses.TryGetValue(observation.Id, out var status))
        {
            observation.LikeCount = status.LikeCount;
            observation.IsLikedByCurrentUser = status.IsLikedByCurrentUser;
        }
    }
}

public async Task<bool> SetLikeAsync(
    int observationId,
    string userId,
    bool isLiked)
{
    return await _repo.SetLikeAsync(observationId, userId, isLiked);
}
    
    public bool TryCreateObservation(
        string userId, string authorName, string email, string text, int taxonId, string? pictureUrl, string? license)
    {
        // En observation skal have en forfatter og en tekst.
        // IsNullOrWhiteSpace fanger også tekst, der kun består af mellemrum.
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(authorName) ||
            string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        // Et billede skal have en licens.
        if (pictureUrl != null && string.IsNullOrWhiteSpace(license))
            return false;

        // Slå det valgte taxon op. Et indsendt ID kan være ugyldigt,
        // selvom brugeren normalt vælger det fra en dropdown.
        var taxon = _repo.GetTaxon(taxonId);
        if (taxon is null)
            return false;

        // Genbrug forfatteren, hvis login-brugeren (userId) allerede har en.
        // Operatoren ?? opretter kun en ny Author, når opslaget giver null.
        // E-mailen bruges til at udfylde den nye forfatters oplysninger.
        var author = _repo.GetAuthorByUserId(userId) ?? new Author
        {
            Name = authorName,
            Email = email,
            UserId = userId
        };

        // Knyt observationen til forfatteren og det valgte taxon.
        var observation = new Observation
        {
            Author = author,
            Taxon = taxon,
            PictureUrl = pictureUrl,
            License = license,

            // Fjern mellemrum før og efter teksten.
            Text = text.Trim(),

            // Brug serverens aktuelle tid i UTC som oprettelsestidspunkt.
            TimeStamp = DateTime.UtcNow
        };

        // InsertPost registrerer observationen til indsættelse.
        // Save skriver ændringerne til databasen. Hvis Author er ny,
        // bliver den gemt sammen med observationen.
        _repo.InsertPost(observation);
        _repo.Save();

        // true betyder, at gemningen blev gennemført.
        return true;
    }

    public bool TryCreateComment(
        string userId, string authorName, string email, string text, int observationId)
    {
        // En kommentar skal have en forfatter, en tekst og et id der knytter den til en obs.
        // IsNullOrWhiteSpace fanger også tekst, der kun består af mellemrum.
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(authorName) ||
            string.IsNullOrWhiteSpace(text) || observationId <= 0) // 0 er svarende til null for int
        {
            return false;
        }

        // Slå den tilknytted observation op. Et indsendt ID kan være ugyldigt,
        // selvom brugeren normalt vælger det fra en dropdown.
        var obs = _repo.GetObservationEntity(observationId);
        if (obs is null)
            return false;

        // Genbrug forfatteren, hvis login-brugeren (userId) allerede har en.
        // Operatoren ?? opretter kun en ny Author, når opslaget giver null.
        // E-mailen bruges til at udfylde den nye forfatters oplysninger.
        var author = _repo.GetAuthorByUserId(userId) ?? new Author
        {
            Name = authorName,
            Email = email,
            UserId = userId
        };

        // Knyt kommentaren til forfatteren og den valgte observation.
        var comment = new Comment
        {
            Author = author,
            Observation = obs,

            // Fjern mellemrum før og efter teksten.
            Text = text.Trim(),

            // Brug serverens aktuelle tid i UTC som oprettelsestidspunkt.
            TimeStamp = DateTime.UtcNow
        };

        // InsertPost registrerer kommentaren til indsættelse.
        // Save skriver ændringerne til databasen. Hvis Author er ny,
        // bliver den gemt sammen med observationen.
        _repo.InsertPost(comment);
        _repo.Save();

        // true betyder, at gemningen blev gennemført.
        return true;
    }

    public bool TryCreateProposal(
        string userId, string authorName, string email, string text, int observationId, int taxonId)
    {
        // En proposal skal have en forfatter, et id der knytter den til en obs, samt et taxon id.
        // IsNullOrWhiteSpace fanger også tekst, der kun består af mellemrum.
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(authorName) || string.IsNullOrWhiteSpace(text) ||
            observationId <= 0 || taxonId <= 0) // 0 er svarende til null for int
        {
            return false;
        }

        // Slå den tilknytted proposal op. Et indsendt ID kan være ugyldigt,
        // selvom brugeren normalt vælger det fra en dropdown.
        var taxon = _repo.GetTaxon(taxonId);
        if (taxon is null)
            return false;

        var obs = _repo.GetObservationEntity(observationId);
        if (obs is null)
            return false;

        // Genbrug forfatteren, hvis login-brugeren (userId) allerede har en.
        // Operatoren ?? opretter kun en ny Author, når opslaget giver null.
        // E-mailen bruges til at udfylde den nye forfatters oplysninger.
        var author = _repo.GetAuthorByUserId(userId) ?? new Author
        {
            Name = authorName,
            Email = email,
            UserId = userId
        };

        // Knyt proposal til forfatteren og den valgte observation.
        var proposal = new Proposal
        {
            Author = author,
            Observation = obs,
            ObservationId = observationId,

            // Fjern mellemrum før og efter teksten.
            Taxon = taxon,
            Text = text.Trim(),

            // Brug serverens aktuelle tid i UTC som oprettelsestidspunkt.
            TimeStamp = DateTime.UtcNow
        };

        // InsertPost registrerer proposal til indsættelse.
        // Save skriver ændringerne til databasen. Hvis Author er ny,
        // bliver den gemt sammen med proposal.
        _repo.InsertPost(proposal);
        _repo.Save();

        // true betyder, at gemningen blev gennemført.
        return true;
    }

}

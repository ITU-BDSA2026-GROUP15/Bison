using System.Net;
using System.Linq;
using Bison.Infrastructure.Repositories;
using Bison.Core.Models;
using Bison.Core.ModelsDTO;

// Contains the information about an observation that is shown on the page.


public interface IObservationService
{
    // Gets a page of observations. Default is page 1

    List<ObservationDto> GetObservations (
        int page = 1,
    string sortOrder = "date");

    // Gets a page of observations from a specific author.
    List<ObservationDto> GetObservationsFromAuthor(
        string author, int page = 1);



    ObservationDto? GetObservationDetails (
        int id);

    List<ProposalDto> GetProposals (int id, int page =1);

    List<CommentDto> GetComments (int id, int page =1);
    
    List<ObservationDto> GetFavouriteObservations(string userId);
    IReadOnlyList<Taxon> GetTaxons();

    // Tries to save an observation for the given author.
    // The e-mail is used if the author needs to be created.
    // taxonId identifies the taxon the user has chosen.
    // Returns true when the observation has been saved, and false
    // if the author name or the text is missing, the taxon does not exist,
    // or there is a picture without a license.
    bool TryCreateObservation(
        string authorName, string email, string text, int taxonId,  string? pictureUrl, string? license);

    bool TryCreateComment(
        string authorName, string email, string text, int observationID);

    bool TryCreateProposal(
        string authorName, string email, string text, int observationId, int taxonId);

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
    
        // Passes the page number on to the database code.
        => _repo.GetObservations(page,sortOrder).ToList();
    

  public List<ObservationDto> GetObservationsFromAuthor(string author, int page=1)
    
        => _repo.GetObservationsByAuthor(author,page).ToList();
    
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
        string authorName, string email, string text, int taxonId, string? pictureUrl, string? license)
    {
        // An observation must have an author and a text.
        // IsNullOrWhiteSpace also catches text that consists only of whitespace.
        if (string.IsNullOrWhiteSpace(authorName) ||
            string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        // A picture must have a license.
        if (pictureUrl != null && string.IsNullOrWhiteSpace(license))
            return false;

        // Look up the chosen taxon. A submitted ID can be invalid,
        // even though the user normally picks it from a dropdown.
        var taxon = _repo.GetTaxon(taxonId);
        if (taxon is null)
            return false;

        // Reuse the author if they already exist.
        // The ?? operator only creates a new Author when the lookup returns null.
        // The e-mail is used to fill in the new author's details.
        var author = _repo.GetAuthorByEmail(email) ?? new Author
        {
            Name = authorName,
            Email = email
        };

        // Link the observation to the author and the chosen taxon.
        var observation = new Observation
        {
            Author = author,
            Taxon = taxon,
            PictureUrl = pictureUrl,
            License = license,

            // Remove whitespace before and after the text.
            Text = text.Trim(),

            // Use the server's current time in UTC as the creation time.
            TimeStamp = DateTime.UtcNow
        };

        // InsertPost registers the observation for insertion.
        // Save writes the changes to the database. If Author is new,
        // it is saved together with the observation.
        _repo.InsertPost(observation);
        _repo.Save();

        // true means the save was completed.
        return true;
    }

    public bool TryCreateComment(
        string authorName, string email, string text, int observationId)
    {
        // A comment must have an author, a text and an id that links it to an obs.
        // IsNullOrWhiteSpace also catches text that consists only of whitespace.
        if (string.IsNullOrWhiteSpace(authorName) ||
            string.IsNullOrWhiteSpace(text) || observationId <= 0) // 0 corresponds to null for int
        {
            return false;
        }

        // Look up the linked observation. A submitted ID can be invalid,
        // even though the user normally picks it from a dropdown.
        var obs = _repo.GetObservationEntity(observationId);
        if (obs is null)
            return false;

        // Reuse the author if they already exist.
        // The ?? operator only creates a new Author when the lookup returns null.
        // The e-mail is used to fill in the new author's details.
        var author = _repo.GetAuthorByName(authorName) ?? new Author
        {
            Name = authorName,
            Email = email
        };

        // Link the comment to the author and the chosen observation.
        var comment = new Comment
        {
            Author = author,
            Observation = obs,

            // Remove whitespace before and after the text.
            Text = text.Trim(),

            // Use the server's current time in UTC as the creation time.
            TimeStamp = DateTime.UtcNow
        };

        // InsertPost registers the comment for insertion.
        // Save writes the changes to the database. If Author is new,
        // it is saved together with the observation.
        _repo.InsertPost(comment);
        _repo.Save();

        // true means the save was completed.
        return true;
    }

    public bool TryCreateProposal(
        string authorName, string email, string text, int observationId, int taxonId)
    {
        // A proposal must have an author, an id that links it to an obs, and a taxon id.
        // IsNullOrWhiteSpace also catches text that consists only of whitespace.
        if (string.IsNullOrWhiteSpace(authorName) || string.IsNullOrWhiteSpace(text) ||
            observationId <= 0 || taxonId <= 0) // 0 corresponds to null for int
        {
            return false;
        }

        // Look up the linked proposal. A submitted ID can be invalid,
        // even though the user normally picks it from a dropdown.
        var taxon = _repo.GetTaxon(taxonId);
        if (taxon is null)
            return false;

        var obs = _repo.GetObservationEntity(observationId);
        if (obs is null)
            return false;

        // Reuse the author if they already exist.
        // The ?? operator only creates a new Author when the lookup returns null.
        // The e-mail is used to fill in the new author's details.
        var author = _repo.GetAuthorByName(authorName) ?? new Author
        {
            Name = authorName,
            Email = email
        };

        // Link the proposal to the author and the chosen observation.
        var proposal = new Proposal
        {
            Author = author,
            Observation = obs,
            ObservationId = observationId,

            // Remove whitespace before and after the text.
            Taxon = taxon,
            Text = text.Trim(),

            // Use the server's current time in UTC as the creation time.
            TimeStamp = DateTime.UtcNow
        };

        // InsertPost registers the proposal for insertion.
        // Save writes the changes to the database. If Author is new,
        // it is saved together with the proposal.
        _repo.InsertPost(proposal);
        _repo.Save();

        // true means the save was completed.
        return true;
    }

}

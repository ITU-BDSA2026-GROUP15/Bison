namespace Bison.Core.ModelsDTO;

public class ObservationDto
{
    public int Id { get; set; }

    public string Text { get; set; } = String.Empty;

    public string TimeStamp { get; set; } = String.Empty;

    public string AuthorName { get; set; } = string.Empty;

    // True if the author has used "Forget me!" and the observation has been detached from the user.
    // Used in views so that "deleted user" does not become a link to /obs/{author}.
    public bool IsAuthorDeleted { get; set; }

    public string DanishVernacularName { get; set; } = string.Empty;

    public string? PictureUrl { get; set; }

    public string? License { get; set; }

    public List<CommentDto> Comments { get; set; } = new();

    public List<ProposalDto> Proposals { get; set; } = new();

    public int LikeCount { get; set; }

    public bool IsLikedByCurrentUser { get; set; }  
}

namespace Bison.Core.ModelsDTO;

public class ObservationDto
{
    public int Id { get; set; }

    public string Text { get; set; } = String.Empty;

    public string TimeStamp { get; set; } = String.Empty;

    public string AuthorName { get; set; } = string.Empty;

    // Forfatterens id, bruges i links til /obs/{AuthorId}, så e-mailen ikke står i URL'en. Null for "deleted user".
    public int? AuthorId { get; set; }

    // True, hvis forfatteren har brugt "Forget me!" og observationen er koblet fra brugeren.
    // Bruges i views, så "deleted user" ikke bliver et link til /obs/{authorId}.
    public bool IsAuthorDeleted { get; set; }

    public string DanishVernacularName { get; set; } = string.Empty;

    public string? PictureUrl { get; set; }

    public string? License { get; set; }

    public List<CommentDto> Comments { get; set; } = new();

    public List<ProposalDto> Proposals { get; set; } = new();

    public int LikeCount { get; set; }

    public bool IsLikedByCurrentUser { get; set; }  
}

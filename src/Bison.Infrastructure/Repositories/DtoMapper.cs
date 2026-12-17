using System.Globalization;
using Bison.Core.Models;
using Bison.Core.ModelsDTO;

namespace Bison.Infrastructure.Repositories;

public static class DtoMapper
{
    // The name shown when a post has been detached from its author via "Forget me!" (Author is null).
    public const string DeletedUserName = "deleted user";

    public static ObservationDto ToObservationDto(Observation o) => new ObservationDto
    {
        Id = o.PostId,
        Text = o.Text,
        TimeStamp = o.TimeStamp.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
        AuthorName = o.Author?.Name ?? DeletedUserName,
        IsAuthorDeleted = o.Author is null,
        DanishVernacularName = o.Taxon?.VernacularName ?? "",
        PictureUrl = o.PictureUrl,
        License = o.License
    };

    public static CommentDto ToCommentDto (Comment c) => new CommentDto
        {
            Id = c.PostId,
            Text = c.Text,
            TimeStamp = c.TimeStamp.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            AuthorName = c.Author?.Name ?? DeletedUserName,

        };

    public static ProposalDto ToProposalDto (Proposal p) => new ProposalDto
        {
            Id = p.PostId,
            Text = p.Text,
            TimeStamp = p.TimeStamp.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            AuthorName = p.Author?.Name ?? DeletedUserName,
            DanishVernacularName = p.Taxon?.VernacularName ?? "",
        };


}

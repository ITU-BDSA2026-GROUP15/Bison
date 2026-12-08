using Bison.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Bison.Infrastructure.Repositories;
using Bison.Core.Models;
using Bison.Core.ModelsDTO;

namespace Bison.Infrastructure.Services;

public interface IUserActivityService
{
    List<ObservationDto> GetObservationsFromAuthor(string author);

    List<CommentDto> GetCommentsFromAuthor(string author);
    List<ProposalDto> GetProposalsFromAuthor(string author);

    // "Forget me!": anonymiserer alle data om forfatteren.
    // keepObservations = true: observationerne bliver online, men vises som "deleted user".
    // keepObservations = false: observationerne soft-deletes også.
    void ForgetUser(string author, bool keepObservations);
}

public class UserActivityService : IUserActivityService
{
    private readonly BisonDBContext _context;

   public UserActivityService(BisonDBContext context)
    {
        _context = context;
    }

    public List<ObservationDto> GetObservationsFromAuthor(string author)
    => _context.Posts.OfType<Observation>()
        .Include(o => o.Author)
        .Include(o => o.Taxon)
        .Where(o => o.Author != null && o.Author.Name == author)
        .OrderByDescending(o => o.TimeStamp)
        .ThenByDescending(o => o.PostId)
        .AsEnumerable()
        .Select(DtoMapper.ToObservationDto)
        .ToList();

    public List<CommentDto> GetCommentsFromAuthor(string author)
        => _context.Posts.OfType<Comment>()
            .Include(c => c.Author)
            .Where(c => c.Author != null && c.Author.Name == author)
            .OrderByDescending(c => c.TimeStamp)
            .AsEnumerable()
            .Select(DtoMapper.ToCommentDto)
            .ToList();

     public List<ProposalDto> GetProposalsFromAuthor(string author)
        => _context.Posts.OfType<Proposal>()
            .Include(p => p.Author)
            .Include(p => p.Taxon)
            .Where(p => p.Author != null && p.Author.Name == author)
            .OrderByDescending(p => p.TimeStamp)
            .AsEnumerable()
            .Select(DtoMapper.ToProposalDto)
            .ToList();

    public void ForgetUser(string author, bool keepObservations)
    {
        var authorEntity = _context.Authors.FirstOrDefault(a => a.Name == author);

        // Brugeren har aldrig skrevet noget, så der findes ingen Author-række at anonymisere.
        if (authorEntity is null) return;

        // Alle forfatterens observations, comments og proposals (query filteret springer allerede slettede over).
        var posts = _context.Posts
            .Where(p => p.AuthorId == authorEntity.AuthorId)
            .ToList();

        var deletedObservationIds = new List<int>();

        foreach (var post in posts)
        {
            // Kobl posten fra brugeren. Den vises herefter som "deleted user".
            post.AuthorId = null;
            post.Author = null;

            if (post is Observation)
            {
                if (!keepObservations)
                {
                    // Soft delete (Lock 12.4.4): rækken bliver, men hentes aldrig igen.
                    post.IsDeleted = true;
                    deletedObservationIds.Add(post.PostId);
                }
            }
            else
            {
                // Comments og proposals anonymiseres altid ved (soft) sletning.
                post.IsDeleted = true;
            }
        }

        // Andre brugeres comments og proposals på de slettede observationer skal heller ikke vises længere,
        // ellers dukker de fx op på deres AboutMe-side, selvom observationen er væk.
        foreach (var comment in _context.Comments.Where(c => deletedObservationIds.Contains(c.ObservationId)))
        {
            comment.IsDeleted = true;
        }

        foreach (var proposal in _context.Proposals.Where(p => deletedObservationIds.Contains(p.ObservationId)))
        {
            proposal.IsDeleted = true;
        }

        // Personlige data (navn og e-mail) slettes rigtigt, ikke kun soft-deletes.
        _context.Authors.Remove(authorEntity);

        // Ét SaveChanges = én transaktion: enten sker det hele, eller intet af det. Atomicity fra DB-course
        _context.SaveChanges();
    }
}
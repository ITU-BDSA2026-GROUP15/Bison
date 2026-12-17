using Bison.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Bison.Infrastructure.Repositories;
using Bison.Core.Models;
using Bison.Core.ModelsDTO;

namespace Bison.Infrastructure.Services;

public interface IUserActivityService
{
    List<ObservationDto> GetObservationsByEmail(string email);

    List<CommentDto> GetCommentsByEmail(string email);
    List<ProposalDto> GetProposalsByEmail(string email);

    // "Forget me!": anonymizes all data about the author.
    // keepObservations = true: the observations stay online but are shown as "deleted user".
    // keepObservations = false: the observations are soft-deleted as well.
    void ForgetUser(string email, bool keepObservations);
}

public class UserActivityService : IUserActivityService
{
    private readonly BisonDBContext _context;

   public UserActivityService(BisonDBContext context)
    {
        _context = context;
    }

    public List<ObservationDto> GetObservationsByEmail(string email)
    => _context.Posts.OfType<Observation>()
        .Include(o => o.Author)
        .Include(o => o.Taxon)
        .Where(o => o.Author != null && o.Author.Email == email)        
        .OrderByDescending(o => o.TimeStamp)
        .ThenByDescending(o => o.PostId)
        .AsEnumerable()
        .Select(DtoMapper.ToObservationDto)
        .ToList();

    public List<CommentDto> GetCommentsByEmail(string email)
        => _context.Posts.OfType<Comment>()
            .Include(c => c.Author)
            .Where(o => o.Author != null && o.Author.Email == email)
            .OrderByDescending(c => c.TimeStamp)
            .AsEnumerable()
            .Select(DtoMapper.ToCommentDto)
            .ToList();

     public List<ProposalDto> GetProposalsByEmail(string email)
        => _context.Posts.OfType<Proposal>()
            .Include(p => p.Author)
            .Include(p => p.Taxon)
        .Where(o => o.Author != null && o.Author.Email == email)            .OrderByDescending(p => p.TimeStamp)
            .AsEnumerable()
            .Select(DtoMapper.ToProposalDto)
            .ToList();

    public void ForgetUser(string email, bool keepObservations)
    {
        var authorEntity = _context.Authors.FirstOrDefault(a => a.Email == email);

        // The user has never written anything, so there is no Author row to anonymize.
        if (authorEntity is null) return;

        // All of the author's observations, comments and proposals (the query filter already skips deleted ones).
        var posts = _context.Posts
            .Where(p => p.AuthorId == authorEntity.AuthorId)
            .ToList();

        var deletedObservationIds = new List<int>();

        foreach (var post in posts)
        {
            // Detach the post from the user. From now on it is shown as "deleted user".
            post.AuthorId = null;
            post.Author = null;

            if (post is Observation)
            {
                if (!keepObservations)
                {
                    // Soft delete (Lock 12.4.4): the row stays, but is never loaded again.
                    post.IsDeleted = true;
                    deletedObservationIds.Add(post.PostId);
                }
            }
            else
            {
                // Comments and proposals are always anonymized on (soft) deletion.
                post.IsDeleted = true;
            }
        }

        // Other users' comments and proposals on the deleted observations should not be shown anymore either,
        // otherwise they show up, e.g., on their AboutMe page even though the observation is gone.
        foreach (var comment in _context.Comments.Where(c => deletedObservationIds.Contains(c.ObservationId)))
        {
            comment.IsDeleted = true;
        }

        foreach (var proposal in _context.Proposals.Where(p => deletedObservationIds.Contains(p.ObservationId)))
        {
            proposal.IsDeleted = true;
        }

        // Personal data (name and e-mail) is actually deleted, not just soft-deleted.
        _context.Authors.Remove(authorEntity);

        // One SaveChanges = one transaction: either all of it happens, or none of it. Atomicity from DB-course
        _context.SaveChanges();
    }
}
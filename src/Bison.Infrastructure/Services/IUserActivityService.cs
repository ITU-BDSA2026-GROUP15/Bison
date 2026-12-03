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
}

public class UserActivityService : IUserActivityService
{
    private readonly BisonDBContext _context;
    private readonly IObservationService _observations;


   public UserActivityService(BisonDBContext context, IObservationService observations)
    {
        _context = context;
        _observations = observations;
    }

    public List<ObservationDto> GetObservationsFromAuthor(string author)
    => _context.Posts.OfType<Observation>()
        .Include(o => o.Author)
        .Include(o => o.Taxon)
        .Where(o => o.Author.Name == author)
        .OrderByDescending(o => o.TimeStamp)
        .ThenByDescending(o => o.PostId)
        .AsEnumerable()
        .Select(DtoMapper.ToObservationDto)
        .ToList();

    public List<CommentDto> GetCommentsFromAuthor(string author)
        => _context.Posts.OfType<Comment>()
            .Include(c => c.Author)
            .Where(c => c.Author.Name == author)
            .OrderByDescending(c => c.TimeStamp)
            .AsEnumerable()
            .Select(DtoMapper.ToCommentDto)
            .ToList();

     public List<ProposalDto> GetProposalsFromAuthor(string author)
        => _context.Posts.OfType<Proposal>()
            .Include(p => p.Author)
            .Include(p => p.Taxon)
            .Where(p => p.Author.Name == author)
            .OrderByDescending(p => p.TimeStamp)
            .AsEnumerable()
            .Select(DtoMapper.ToProposalDto)
            .ToList();
}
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
    => _observations.GetObservationsFromAuthor(author);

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
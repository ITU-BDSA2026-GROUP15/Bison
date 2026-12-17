using Bison.Core.Models;
using Bison.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Bison.Core.ModelsDTO;

//communicates with the database and returns psot objects determned by the generic type <T>

namespace Bison.Infrastructure.Repositories
{
    public class PostRepository : IPostRepository
    {
        //database context is defined as a variabel

        private const int PageSize = 32;
        private BisonDBContext _context;


        public PostRepository(BisonDBContext context)
        {
            _context = context;
        }



        //create
        public void InsertPost(Post post)
        {
            _context.Posts.Add(post);
        }

        //read


        public Post? GetPost(int id)
        {
            return _context.Posts.Find(id);
        }

        public IEnumerable<ObservationDto> GetObservations (int page, string sortOrder="date")
        {
            page =Math.Max(1, page);
            int offset = (page-1) * PageSize;
            
            IQueryable<Observation> query= _context.Posts.OfType<Observation>()
                .Include(o => o.Author)
                .Include(o => o.Taxon);

            if(sortOrder == "popularity")
                {
                    query = query.OrderByDescending(o => o.likes.Count())
                    .ThenByDescending(o => o.PostId);
            
                }
                else
                {
                    query= query.OrderByDescending(o => o.TimeStamp)
                    .ThenByDescending(o => o.PostId);
                    
                }
                return query
                .Skip(offset)
                .Take(PageSize)
                .AsEnumerable()
                .Select(DtoMapper.ToObservationDto) 
                .ToList();

        }

        public IEnumerable<ObservationDto> GetObservationsByAuthor (string author, int page)
        {
            page = Math.Max(1, page);
            int offset = (page-1)* PageSize;

            return _context.Posts.OfType<Observation>()
                .Include(o => o.Author)
                .Include(o => o.Taxon)
                .Where(o => o.Author != null && o.Author.Name == author)
                .OrderByDescending(o=> o.TimeStamp)
                .ThenByDescending(o => o.PostId)
                .Skip(offset)
                .Take(PageSize)
                .AsEnumerable()
                .Select(DtoMapper.ToObservationDto) //For later
                .ToList();


        }
        public IEnumerable<ObservationDto> GetFavouriteObservations (String userId)
        {
            return _context.Posts
                .OfType<Observation>()
                .Where(observation =>
                    _context.ObservationLikes.Any(like =>
                    like.ObservationId == observation.PostId &&
                    like.UserId == userId))
                .Include(observation => observation.Author)
                .Include(observation => observation.Taxon)
                .OrderByDescending(observation => observation.TimeStamp)
                .ThenByDescending(observation => observation.PostId)
                .AsEnumerable()
                .Select(DtoMapper.ToObservationDto)
                .ToList();
        }

        //update
        public void UpdatePost(Post post)
        {
            _context.Entry(post).State = EntityState.Modified;
        }

        public void DeletePost(int id)
        {
            Post? post = _context.Posts.Find(id);
            if ( post != null)
            {
                _context.Posts.Remove(post);
            }

        }

        public void Save()
        {
            _context.SaveChanges();
        }

        private bool disposed = false;

        protected virtual void Dispose (bool disposing)
        {
            if (!this.disposed)
            {
                if (disposing)
                {
                    _context.Dispose();
                }
            }
            this.disposed = true;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }


        //Implementation of GetObservationDetails, getComments, GetProposals
        // from interface methods.
        public Observation? GetObservationEntity(int id)
        {
            return _context.Posts.OfType<Observation>()
                .Include(o => o.Author)
                .Include(o => o.Taxon)
                .FirstOrDefault(o => o.PostId == id);
        }

        public ObservationDto? GetObservationDetails (int id)
        {
            var o = GetObservationEntity(id);
            if(o is null) return null;

            var dto = DtoMapper.ToObservationDto(o);
            dto.Comments = GetComments(id).ToList();
            dto.Proposals = GetProposals(id).ToList();

            return dto;

        }
        public IEnumerable<CommentDto> GetComments (int observationId)
        {
            return _context.Posts.OfType<Comment>()
                .Include (c => c.Author)
                .Where (c=> c.ObservationId == observationId)
                .AsEnumerable()
                .Select(DtoMapper.ToCommentDto)
                .ToList();
        }

        public IEnumerable<ProposalDto> GetProposals (int observationId)
        {
            return _context.Posts.OfType<Proposal>()
                .Include(p=> p.Author)
                .Include(p => p.Taxon)
                .Where(p => p.ObservationId == observationId)
                .AsEnumerable()
                .Select(DtoMapper.ToProposalDto)
                .ToList();
        }



        public Taxon? GetTaxon(int id)
        {
            return _context.Taxons.OfType<Taxon>()
                .FirstOrDefault(o => o.TaxonId == id);
        }


        public List<Observation> GetAllObservations()
        {
            //loads all taxons to reference the parent taxon
            _context.Taxons.Load();

            return _context.Posts.OfType<Observation>()
                .Include(p => p.Author)
                .Include(p => p.Taxon)
                .Include(p => p.likes)
                .ToList();
        }

        //FOR LIKES FEATURE

        public async Task<Dictionary<int, (int LikeCount, bool IsLikedByCurrentUser)>>
            GetLikeStatusesAsync(int[] observationIds, string? currentUserId)
        {
            var statuses = await _context.ObservationLikes
                .Where(like => observationIds.Contains(like.ObservationId))
                .GroupBy(like => like.ObservationId)
                .Select(group => new
                {
            ObservationId = group.Key,
            LikeCount = group.Count(),
            IsLikedByCurrentUser = currentUserId != null &&
                group.Any(like => like.UserId == currentUserId)
        })
        .ToListAsync();

    return statuses.ToDictionary(
        status => status.ObservationId,
        status => (status.LikeCount, status.IsLikedByCurrentUser));
}

    public async Task<bool> SetLikeAsync(
    int observationId, string userId, bool isLiked)
    {
        var observationExists = await _context.Posts
            .OfType<Observation>()
            .AnyAsync(observation => observation.PostId == observationId);

        if (!observationExists)
            return false;

        var existingLike = await _context.ObservationLikes
            .FindAsync(observationId, userId);

        if (isLiked && existingLike is null)
            {
                _context.ObservationLikes.Add(new ObservationLike
                {
                    ObservationId = observationId,
                    UserId = userId
                });
            }
        else if (!isLiked && existingLike is not null)
            {
                _context.ObservationLikes.Remove(existingLike);
            }

            await _context.SaveChangesAsync();
            return true;
        }


        public Author? GetAuthorByName(string name)
        {
            return _context.Authors.FirstOrDefault(author => author.Name == name);
        }

         public Author? GetAuthorByEmail(string email)
        {
            return _context.Authors.FirstOrDefault(author => author.Email == email);
        }

        public IReadOnlyList<Taxon> GetTaxons()
        {
            // The form only needs to read the taxons, so EF does not need to track them.
            return _context.Taxons
                .AsNoTracking()
                .OrderBy(taxon => taxon.VernacularName ?? taxon.dwc_TaxonID)
                .ThenBy(taxon => taxon.TaxonId)
                .ToList();
        }


    }
}



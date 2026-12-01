using Bison.Core.Models;
using Bison.Core.ModelsDTO;
using Bison.Infrastructure.DafnyWrapper;
using Bison.Infrastructure.Repositories;

namespace Bison.Infrastructure.Services;

public interface IFilterService{
    public List<ObservationDto> GetObservationsFromTaxon (int taxonId, int page = 1, string sortOrder = "date");
}

public class FilterService : IFilterService
{
    
    private readonly IPostRepository _repo;

    public FilterService(IPostRepository repo)
    {
        _repo = repo;
    }

    private const int PageSize = 32;

    public List<ObservationDto> GetObservationsFromTaxon(int taxonId, int page = 1, string sortOrder = "date")
    {
        page = Math.Max(1, page);

        var root = _repo.GetTaxon(taxonId);
        if (root is null)
        {
            return new List<ObservationDto>();
        }

        //wrapping an observation to a DafnyObservation
        var dafnyObs = _repo.GetAllObservations().Select(obs => new DafnyObservation(obs)).ToArray();

        //converting to a dafny-sequence, which is the parameter for the wrapper class
        var input = Sequence<DafnyObservation>.FromArray(dafnyObs);

        var dafnyRoot = new DafnyTaxon(root);

        //calling the wrapper, and verify the filtering
        var result = DafnyWrapper.Wrap.Filter(dafnyRoot, input);

       
        var filteredObservations = result.Elements
            .Select(daf => daf.Observation);

        //unwrapping from dafnyObservation to Observation and convert to ViewModel
        var observations = filteredObservations;
        
        observations = observations.Skip((page - 1) * PageSize);

            if(sortOrder == "popularity"){
                observations=observations.OrderByDescending(o => o.likes.Count())
                .ThenByDescending(o => o.PostId);
    }   else {

                observations=observations
                .OrderByDescending(o => o.TimeStamp)
                .ThenByDescending(o => o.PostId);
                }

                return observations

            .Take(PageSize)
            .Select(observation => DtoMapper.ToObservationDto(observation))
            .ToList();
    }
}

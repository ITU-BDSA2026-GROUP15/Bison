namespace Bison.Core.Models;

// The C# implementation of the {:extern} class Observation from src/Bison.Infrastructure/Dafny/dafnyModels.dfy.
public class DafnyObservation
{
    // The original observation.
    public Observation Observation { get; }

    public DafnyObservation(Observation observation)
    {
        // Dafny types can never be null, so we fail early (in the constructor) if there is an error.
        Observation = observation ?? throw new ArgumentNullException(nameof(observation));
    }

    // Called by the generated FilterBy code. Throws an error if Taxon has not been loaded from the database
    // (e.g. with .Include(o => o.Taxon)), instead of returning null.
    public DafnyTaxon getTaxon()
    {
        return new DafnyTaxon(Observation.Taxon);
    }
}

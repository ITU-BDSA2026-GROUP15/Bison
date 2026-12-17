namespace Bison.Core.Models;

// The C# implementation of the {:extern} class Taxon from src/Bison.Infrastructure/Dafny/dafnyModels.dfy.
public class DafnyTaxon
{
    // The "real" EF taxon that this Dafny taxon represents.
    public Taxon Taxon { get; }

    public DafnyTaxon(Taxon taxon)
    {
        // Dafny types can never be null, so we fail early (in the constructor) if there is an error.
        Taxon = taxon ?? throw new ArgumentNullException(nameof(taxon));
    }

    public bool isSubTaxon(DafnyTaxon ancestor)
    {
        if (ancestor?.Taxon == null) return false;

        Taxon? current = this.Taxon;

        while (current != null)
        {
           if (current.TaxonId == ancestor.Taxon.TaxonId) return true;

            current = current.Parent;
        }
        return false;
    }
}

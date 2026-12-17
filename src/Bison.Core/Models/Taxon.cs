namespace Bison.Core.Models;

// Represents a taxon with its identifiers, Danish name, and place in the taxonomy.
public class Taxon {
    // Internal database identifier.
    public int TaxonId { get; set; }
    // I did not know but it is "Darwin Core identifier" for this taxon.
    public string dwc_TaxonID { get; set; } = string.Empty;
    public string? VernacularName { get; set; }

    // The root of the taxon tree has no parent.
    //If all taxons in  joined.csv have a parent ID, the topmost parent must lie outside the dataset.
    public int? ParentId { get; set; }

    public Taxon? Parent { get; set; }

    // Contains the immediate child taxa.
    public ICollection<Taxon> Children { get; set; } = new List<Taxon>();
}

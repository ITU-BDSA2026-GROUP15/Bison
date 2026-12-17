using System.Globalization;
using System.Reflection;
using CsvHelper;

namespace Bison.Core;

// in this class we read from the csv file we got on learnit, but it is embedded so it has to be read extra carefully, so to speak


/*
In this Taxonomy class the file joined.csv is loaded, which is embedded (maybe for a better running time).
The ReadTaxonsFromResource() we return a objects with the taxonID.
The GetById(string taxonId) returns the first element of the sequence that satisfies a condition or a default value if no such element is found.
The GetByVernacularName(string name) returns the taxon object.
The GetSupertaxon(Taxon taxon) returns a taxon object from the parentID
The GetSubtaxa(Taxon taxon) returns the parentID that is the superID
*/
public class Taxonomy
{
    private readonly List<Taxon> _taxons;

    public Taxonomy()
    {
        _taxons = ReadTaxonsFromResource();
    }

    public static List<Taxon> ReadTaxonsFromResource() // returns a list with a taxon record for each row in joined.csv
    {
        var assembly = Assembly.GetExecutingAssembly(); // this is needed because it is an embedded resource (in bytes instead of letters). we need this so we don't accidentally change the file
        using var stream = assembly.GetManifestResourceStream("Bison.Core.joined.csv")
                           ?? throw new InvalidOperationException("Resource not found");  // if it doesn't exist (wrong name), we get null, and then we throw an error

        using var reader = new StreamReader(stream);// here we actually start reading the file
        using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

        var taxons = new List<Taxon>(); // creates an empty list that we put all the different species etc. into afterwards

        csv.Read();
        csv.ReadHeader();

        while (csv.Read())
        {
            // ! means that we know the field is never null
            // if the values can be null, we run that condition ? if true : if false

            var taxonId = csv.GetField("dwc:taxonID")!;
            var parentId = string.IsNullOrEmpty(csv.GetField("dwc:parentNameUsageID")) ? null : csv.GetField("dwc:parentNameUsageID");
            var rank = csv.GetField("dwc:taxonRank")!;                         // the level it is at, from order to family, genus, species or subspecies
            var scientificName = csv.GetField("dwc:scientificName")!;                // the Latin name
            var vernacularName = string.IsNullOrEmpty(csv.GetField("dwc:vernacularName")) ? null : csv.GetField("dwc:vernacularName"); // the Danish name

            // creates a taxon from the five fields and adds it to the list
            taxons.Add(new Taxon(taxonId, parentId, rank, scientificName, vernacularName));
        }

        return taxons;
    }

    public Taxon? GetById(string taxonId)
    {
        return _taxons.FirstOrDefault(t => t.TaxonId == taxonId); // finds the first taxon whose id matches
    }

    public Taxon? GetByVernacularName(string name)
    {
        return _taxons.FirstOrDefault(t => t.VernacularName == name); // finds the first taxon whose name matches
    }

    public Taxon? GetSupertaxon(Taxon taxon)
    {
        return _taxons.FirstOrDefault(t => t.TaxonId == taxon.ParentId); // finds the first taxon whose id matches the parent's id
    }

    public List<Taxon> GetSubtaxa(Taxon taxon)
    {
        return _taxons.Where(t => t.ParentId == taxon.TaxonId).ToList(); //finds the children of the taxon you enter
    }

    // GetById returns null when the taxon ID does not exist in the taxonomy.
    // Checks whether the given taxon ID exists in the taxonomy.
    public static bool TaxonExists(Taxonomy taxonomy, string taxonId)
    {
         // A result other than null means the taxon exists.
        return taxonomy.GetById(taxonId) is not null;
    }

}

using Bison.Core.Models;

namespace Bison.Razor.Tests;

public class LikeIntegrationTests
{
    private const string Anne = "user-anne";
    private const string Theo = "user-theo";

    // Saves one observation and returns its id to use in tests
    private static int AddObservation(InMemoryDb db, string text)
    {
        using var context = db.CreateContext();
        var observation = new Observation
        {
            Author = new Author { Name = "Johan", Email = "johan@example.test" },
            Taxon = new Taxon { dwc_TaxonID = "test-taxon", VernacularName = "Testfugl" },
            Text = text,
            TimeStamp = new DateTime(2026, 1, 1)
        };
        context.Observations.Add(observation);
        context.SaveChanges();
        return observation.PostId;
    }
}

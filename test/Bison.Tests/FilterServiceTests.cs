using Bison.Core.Models;
using Bison.Infrastructure.Repositories;
using Bison.Infrastructure.Services;

namespace Bison.Tests;

// Each test creates its own InMemoryDb, because the tests have different data
// and reuse the same TaxonIds. A shared database would mix them up.
public class FilterServiceTests
{
    // Tests that an unknown taxon gives an empty list.
    [Fact]
    public void getObservationsFromTaxon_unknownTaxon_returnsEmptyList()
    {
        //arrange
        // InMemoryDb gives an empty, isolated database with the tables created.
        // using var makes sure the database is closed when the test ends.
        using var db = new InMemoryDb();
        using var context = db.CreateContext();

        // The repository gets access to the test database through context.
        using var repository = new PostRepository(context);

        // FilterService gets the repository through its constructor.
        var service = new FilterService(repository);

        //act - Search for taxon 999, which does not exist in the empty database.
        var result = service.GetObservationsFromTaxon(999);

        //assert - Check that the result is an empty list.
        Assert.Empty(result);
    }

    [Fact] //- Tests that a known taxon gives the expected observation.
    public void GetObservationsFromTaxon_ExactMatch_ReturnsObservation()
    {
        // InMemoryDb gives an empty, isolated database with the tables created.
        using var db = new InMemoryDb();
        using var context = db.CreateContext();

        // Creates the taxon we filter on later.
        //vernacularName is the Danish name shown in the view, from taxon.cs
        var taxon = new Taxon
        {
            TaxonId = 1,
            VernacularName = "Ænder"
        };

        // The observation must have an author that the service can read.
        var author = new Author
        {
            Name = "Anne",
            Email = "anne@example.test"
        };

        // Taxon = taxon links the observation directly to the taxon above.
        // Author = author links the observation to the author.
        var observation = new Observation
        {
            Taxon = taxon,
            Author = author,
            Text = "En and ved søen",
            TimeStamp = new DateTime(2026, 1, 1, 12, 0, 0)
        };

        // Add marks the observation and the linked new objects for insertion.
        context.Observations.Add(observation);

        // Saves the observation, the taxon and the author in the test database.
        context.SaveChanges();

        // Removes the objects from the context's memory.
        // The repository therefore has to load the data from the database again.
        context.ChangeTracker.Clear();

        // Creates the repository and gives it to the filter service.
        using var repository = new PostRepository(context);
        var service = new FilterService(repository);

        // act - Search for taxon 1, which we just created in the database.
        var result = service.GetObservationsFromTaxon(1);

        // assert - Check that the result contains exactly one observation, and that it is the expected one.

        // Single checks that the result contains exactly one element.
        // That element is returned and stored in actual.
        var actual = Assert.Single(result);

        // Checks that the result contains the expected observation.
        // Message is the view model's name for the observation's Text.
        Assert.Equal("En and ved søen", actual.Text);
        Assert.Equal("Anne", actual.AuthorName);
    }

    // Tests that observations from a subgroup are also included in the result.
    [Fact]
    public void GetObservationsFromTaxon_Subtaxon_ReturnsObservation()
    {
        //arrange
        // InMemoryDb gives an empty, isolated database with the tables created.
        using var db = new InMemoryDb();
        using var context = db.CreateContext();

        // Creates the parent taxon that we want to filter on.
        var parentTaxon = new Taxon
        {
            TaxonId = 1,
            VernacularName = "Andefugle"
        };

        // Creates a subTaxon.
        // Parent links Ænder to the parent taxon Andefugle.
        var childTaxon = new Taxon
        {
            TaxonId = 2,
            VernacularName = "Ænder",
            Parent = parentTaxon
        };
        // Creates a taxon that is not related to Andefugle.
        var unrelatedTaxon = new Taxon
        {
            TaxonId = 10,
            VernacularName = "Solsort"
        };

        // Creates the observation's author.
        var author = new Author
        {
            Name = "Anne",
            Email = "anne@example.test"
        };

        // The observation is linked to the subTaxon Ænder.
        var observation = new Observation
        {
            Taxon = childTaxon,
            Author = author,
            Text = "En and ved søen",
            TimeStamp = new DateTime(2026, 1, 1, 12, 0, 0)
        };

        var unrelatedObservation = new Observation
        {
            Taxon = unrelatedTaxon,
            Author = author,
            Text = "En solsort i haven",
            TimeStamp = new DateTime(2026, 1, 1, 12, 0, 0)
        };

        // Adds the observation and the linked objects.
        // EF Core also follows the relation from childTaxon to parentTaxon.
        context.Observations.AddRange(observation, unrelatedObservation);

        // Saves the author, both taxons and the observation in the database.
        context.SaveChanges();

        // Removes the saved objects from the context's memory.
        // The repository has to load the taxons and their relation itself.
        context.ChangeTracker.Clear();

        // Creates the repository and the filter service with the test database.
        using var repository = new PostRepository(context);
        var service = new FilterService(repository);

        //act
        // Filters on Andefugle, even though the observation is linked to Ænder.
        var result = service.GetObservationsFromTaxon(1);

        //assert
        // Checks that exactly one observation is returned.
        var actual = Assert.Single(result);

        // Checks that the observation from the subtaxon is included.
        Assert.Equal("En and ved søen", actual.Text);
    }

    // tests that paging works, when filtering on a taxon - 40 observations is 32 on first page and 8 on the second
    [Theory]
    [InlineData("date")]
    [InlineData("popularity")]
    public void GetObservationsFromTaxon_TwoPages_ShowsEveryObservationOnce(string sortOrder)
    {
        // arrange
        using var db = new InMemoryDb();
        using var context = db.CreateContext();

        var taxon = new Taxon { TaxonId = 1, VernacularName = "Ænder" };
        var author = new Author { Name = "Anne", Email = "anne@example.test" };

        for (var i = 1; i <= 40; i++)
        {
            context.Observations.Add(new Observation
            {
                Taxon = taxon,
                Author = author,
                Text = $"Observation {i}",
                TimeStamp = new DateTime(2026, 1, 1).AddDays(i)
            });
        }

        context.SaveChanges();
        context.ChangeTracker.Clear();

        using var repository = new PostRepository(context);
        var service = new FilterService(repository);

        // act
        var page1 = service.GetObservationsFromTaxon(1, 1, sortOrder);
        var page2 = service.GetObservationsFromTaxon(1, 2, sortOrder);

        // assert
        Assert.Equal(32, page1.Count);
        Assert.Equal(8, page2.Count);

        var allIds = page1.Concat(page2).Select(o => o.Id).ToList();
        Assert.Equal(40, allIds.Distinct().Count()); // distinct removes duplicates -> if fewer than 40, some are shown more than once and others are missing

        Assert.Equal("Observation 40", page1.First().Text); // newest on first page
        Assert.Equal("Observation 1", page2.Last().Text);
    }
}

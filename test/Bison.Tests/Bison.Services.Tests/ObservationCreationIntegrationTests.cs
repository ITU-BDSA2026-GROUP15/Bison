using Bison.Core.Models;
using Bison.Infrastructure.Repositories;
using Bison.Infrastructure.Services;

namespace Bison.Tests;

public class ObservationCreationIntegrationTest
{
    [Fact] //fact lets us make the test method without parameters. Marks the method as an xUnit test without test data.
    public void tryCreateObservationThatAppearsInPublicAndAuthorLists()
    {
        //arrange - InMemoryDb gives an empty, isolated database with the tables created.
        // The test writes data, so it gets its own database.
        using var db = new InMemoryDb();
        using var writeContext = db.CreateContext();

        var taxon = new Taxon
        {
            TaxonId = 1,
            VernacularName = "Test-solsort"
        };

        writeContext.Taxons.Add(taxon);
        writeContext.SaveChanges();

        using var writeRepository = new PostRepository(writeContext);
        var writeService = new ObservationService(writeRepository);

        const string authorName = "Anne";
        const string authorEmail = "anne@example.test";
        const string observationText = "Jeg så en solsort i haven";

        //act - Create an observation for an author that does not exist yet.
        var created = writeService.TryCreateObservation(authorName , authorEmail, observationText,  taxon.TaxonId, null, null);

        // Assert: Read back with a new context on the same database,
        // so we check what was actually saved.
        Assert.True(created);

        using var readContext = db.CreateContext();
        using var readRepository = new PostRepository(readContext);
        var readService = new ObservationService(readRepository);

        var publicObservation = Assert.Single(readService.GetObservations());
        var authorObservation = Assert.Single(
            readService.GetObservationsFromAuthor(authorName));

        Assert.Equal(authorName, publicObservation.AuthorName);
        Assert.Equal(observationText, publicObservation.Text);

        Assert.Equal(publicObservation.Id, authorObservation.Id);
        Assert.Equal(publicObservation.AuthorName, authorObservation.AuthorName);
        Assert.Equal(publicObservation.Comments, authorObservation.Comments);
        Assert.Equal(publicObservation.DanishVernacularName, authorObservation.DanishVernacularName);
        Assert.Equal(publicObservation.TimeStamp, authorObservation.TimeStamp);
    }
}

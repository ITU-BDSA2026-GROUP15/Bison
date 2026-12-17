using Bison.Core.Models;
using Bison.Infrastructure.Repositories;
using Bison.Infrastructure.Services;

namespace Bison.Tests;

public class ObservationCreationUnitTest
{


[Fact]
 public void tryCreateObservationFromVaildTaxon()
    {
        //arrange - reporsitorty already knows the taxon and the author
        //so we can create an observation with an existing taxon and author

        var taxon = new Taxon{TaxonId = 1, VernacularName = "Solsort"};
        var author = new Author{Name = "Anne", Email = "anne@example.com"};

        using var repository = new TestRepository(taxon, author);
        var service = new ObservationService(repository);

        //act - tries to create an observation from the taxon and the author that the repository knows.

        var created = service.TryCreateObservation( author.Name , author.Email,"Jeg så en solsort i haven",  taxon.TaxonId, null, null);


        //assert - expects the service to return true and send an
        // observation with the chosen taxon, the correct author and the
        // entered text to the repository.also expects Save() to be called.

        //same means that it is the same instance of the object that we expect.
        Assert.True(created,"Observation was created successfully");
        var observation = Assert.IsType<Observation>(repository.InsertedPost);
        Assert.Same(taxon, observation.Taxon);
        Assert.Same(author, observation.Author);
        Assert.Equal("Jeg så en solsort i haven", observation.Text);
        Assert.True(repository.SaveCalled);
    }

    [Fact]
    public void tryCreateObservationFromUnknownTaxon()
    {
        //arrange - reporsitorty already knows the taxon and the author
        //so we can create an observation with an existing taxon and author

        var taxon = new Taxon{TaxonId = 1,};
        var author = new Author{Name = "Anne", Email = "anne@example.com"};
        using var repository = new TestRepository(taxon, author);
        var service = new ObservationService(repository);
        //act - 999 is an unknown taxon id
        var created = service.TryCreateObservation( author.Name , author.Email,"Jeg så en fugl",  999, null, null);




        //assert - AssertFalse tests whether the service returns false,
        // and that the repository does not receive any observation and Save() is not called.

        //Assert.Null tests whether repository.InsertedPost is null,
        // which means that no observation was created.
        Assert.False(created,"Observation was not created successfully");
        Assert.Null(repository.InsertedPost);
        Assert.False(repository.SaveCalled);
    }

    // makes sure a picture has a license otherwise it won't be saved
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TryCreateObservation_PictureWithoutLicense_IsNotSaved(string? license)
    {
        // arrange
        var taxon = new Taxon { TaxonId = 1, VernacularName = "Solsort" };
        var author = new Author { Name = "Anne", Email = "anne@example.com" };
        using var repository = new TestRepository(taxon, author);
        var service = new ObservationService(repository);

        // act
        var result = service.TryCreateObservation(
            author.Name, author.Email, "En solsort", taxon.TaxonId, "/uploads/solsort.jpg", license);

        // assert
        Assert.False(result);
        Assert.Null(repository.InsertedPost);
        Assert.False(repository.SaveCalled);
    }
}

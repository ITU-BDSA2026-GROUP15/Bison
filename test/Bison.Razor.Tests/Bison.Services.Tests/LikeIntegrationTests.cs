using Bison.Core.Models;
using Bison.Infrastructure.Repositories;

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

    [Fact]
    // Test to make sure a user can like an observation and that the like is saved
    public async Task SetLikeAsync_NewLike_IsSaved()
    {
        // arrange
        using var db = new InMemoryDb();
        var id = AddObservation(db, "Heron");
        using var repository = new PostRepository(db.CreateContext());

        // act
        var result = await repository.SetLikeAsync(id, Anne, true);

        // assert - read with a new context, so we know the like is in the database
        Assert.True(result);
        using var context = db.CreateContext();
        var like = Assert.Single(context.ObservationLikes);
        Assert.Equal(id, like.ObservationId);
        Assert.Equal(Anne, like.UserId);
    }

    [Fact]
    // Tests that a user can only like a post once
    public async Task SetLikeAsync_SameUserLikesTwice_OnlyCountsOnce()
    {
        using var db = new InMemoryDb();
        var id = AddObservation(db, "Heron");
        using var repository = new PostRepository(db.CreateContext());

        await repository.SetLikeAsync(id, Anne, true);
        await repository.SetLikeAsync(id, Anne, true);

        using var context = db.CreateContext();
        Assert.Single(context.ObservationLikes);
    }
}

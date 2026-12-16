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

        // assert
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
        // arrange
        using var db = new InMemoryDb();
        var id = AddObservation(db, "Heron");
        using var repository = new PostRepository(db.CreateContext());

        // act
        await repository.SetLikeAsync(id, Anne, true);
        await repository.SetLikeAsync(id, Anne, true);

        // assert
        using var context = db.CreateContext();
        Assert.Single(context.ObservationLikes);
    }

    [Fact]
    // Asserts that if a user unlikes a post, it will only remove that one like
    public async Task SetLikeAsync_Unlike_OnlyRemovesOwnLike()
    {
        // arrange
        using var db = new InMemoryDb();
        var id = AddObservation(db, "Heron");
        using var repository = new PostRepository(db.CreateContext());
        await repository.SetLikeAsync(id, Anne, true);
        await repository.SetLikeAsync(id, Theo, true);

        // act
        var result = await repository.SetLikeAsync(id, Anne, false);

        // assert
        Assert.True(result);
        using var context = db.CreateContext();
        var like = Assert.Single(context.ObservationLikes);
        Assert.Equal(Theo, like.UserId);
    }

    [Fact]
    // Tests that liking a non-existing observation doesn't succeed.
    public async Task SetLikeAsync_UnknownObservation_ReturnsFalse()
    {
        // arrange
        using var db = new InMemoryDb();
        using var repository = new PostRepository(db.CreateContext());

        // act
        var result = await repository.SetLikeAsync(999, Anne, true);

        // assert
        Assert.False(result);
        using var context = db.CreateContext();
        Assert.Empty(context.ObservationLikes);
    }

    [Fact]
    // Asserts that like count is correct when several users like the same observation
    public async Task GetLikeStatusesAsync_SeveralUsers_ReturnsCountAndOwnStatus()
    {
        // arrange
        using var db = new InMemoryDb();
        var id = AddObservation(db, "Heron");
        using var repository = new PostRepository(db.CreateContext());
        await repository.SetLikeAsync(id, Anne, true);
        await repository.SetLikeAsync(id, Theo, true);

        // act
        var forAnne = await repository.GetLikeStatusesAsync(new[] { id }, Anne);
        var forGuest = await repository.GetLikeStatusesAsync(new[] { id }, null);

        // assert
        Assert.Equal(2, forAnne[id].LikeCount);
        Assert.True(forAnne[id].IsLikedByCurrentUser);
        Assert.Equal(2, forGuest[id].LikeCount);
        Assert.False(forGuest[id].IsLikedByCurrentUser);
    }

    [Fact]
    // Tests that "My Observations" page only returns the observations that the user has liked
    public async Task GetFavouriteObservations_OnlyReturnsObservationsLikedByUser()
    {
        // arrange
        using var db = new InMemoryDb();
        var heron = AddObservation(db, "Heron");
        var duck = AddObservation(db, "Duck");
        using var repository = new PostRepository(db.CreateContext());
        await repository.SetLikeAsync(heron, Anne, true);
        await repository.SetLikeAsync(duck, Theo, true);

        // act
        var favourites = repository.GetFavouriteObservations(Anne);

        // assert
        var favourite = Assert.Single(favourites);
        Assert.Equal("Heron", favourite.Text);
    }

    [Fact]
    // Asserts that the sorting feature actually filters by most popular posts
    public async Task GetObservations_SortedByPopularity_MostLikedComesFirst()
    {
        // arrange
        using var db = new InMemoryDb();
        var heron = AddObservation(db, "Heron");
        AddObservation(db, "Duck");
        using var repository = new PostRepository(db.CreateContext());
        await repository.SetLikeAsync(heron, Anne, true);

        // act
        var observations = repository.GetObservations(1, "popularity").ToList();

        // assert
        Assert.Equal("Heron", observations[0].Text);
        Assert.Equal("Duck", observations[1].Text); // duck is newest, so Heron is only first if the likes are counted.
    }
}

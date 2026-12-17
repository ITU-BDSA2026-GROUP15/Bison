using Bison.Infrastructure.Repositories;

namespace Bison.Tests;

// Integration tests of PostRepository against a real (in-memory) SQLite database.
// ARRANGE happens in InMemoryDb.SeedJohanAndYuki(): the tests expect Yuki and Johan to each have one observation.
// Johan's observation makes sure the filtering on author is actually tested.
// If we change SeedJohanAndYuki, these tests must be updated too.
// IntegrationTests.cs no longer uses TestDatabase or Dbfacade.
public class IntegrationTests : IClassFixture<InMemoryDb>, IDisposable
{
    // The DBFacade the tests call - points to the test database instead of bison.db.
    private readonly PostRepository _repo;

    public IntegrationTests(InMemoryDb testDb)
    {
        // No DI container here: we create the DBFacade ourselves and give it the test database's path.
       testDb.SeedJohanAndYuki();

       _repo=new PostRepository(testDb.CreateContext());
    }

    [Fact]
    public void GetObservations_ReturnsObservationsFromDatabase()
    {
        // ACT
        var observations = _repo.GetObservations(1);

        // ASSERT
        Assert.Contains(observations, o => 
        o.AuthorName == "Yuki" &&
        o.Text == "A Least Bittern resting on a sandbank. Stays within cover almost all the time.");
    }

    [Fact]
    public void GetObservationsFromAuthor_ReturnsOnlyThatAuthor()
    {
        var observations = _repo.GetObservationsByAuthor("Yuki", 1);

        // ASSERT
        // All observations must be Yuki's.
        Assert.NotEmpty(observations);
        Assert.All(observations, o => Assert.Equal("Yuki", o.AuthorName));
    }


public void Dispose()
    {
        _repo.Dispose();
    }

}
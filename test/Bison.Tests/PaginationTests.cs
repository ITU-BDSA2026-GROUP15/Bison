using System.Text.RegularExpressions;
using Bison.Core.Models;
using Bison.Infrastructure.Data;

namespace Bison.Tests;

// IClassFixture makes all tests in the class share one in-memory database and one webapp.
// This is safe because the tests only read data.
public class PaginationTests : IClassFixture<InMemoryDb>
{
    private readonly HttpClient _client;

    public PaginationTests(InMemoryDb db)
    {
        // Test data must go in BEFORE the app starts. Program.cs only seeds the database
        // if there are no authors and posts already.
        using (var context = db.CreateContext())
        {
            // The constructor runs for each test, but the database is shared.
            // Therefore we only seed if the database is empty.
            if (!context.Authors.Any())
            {
                SeedData(context);
            }
        }

        // The client sends HTTP requests to the test app without a real network port.
        _client = db.CreateWebApp().CreateClient();
    }

    // Inserts 69 observations: 65 from Peter and 4 from Paul.
    private static void SeedData(BisonDBContext context)
    {
        var peter = new Author
        {
            Name = "Peter",
            Email = "peter@example.test"
        };

        var paul = new Author
        {
            Name = "Paul",
            Email = "paul@example.test"
        };

        var taxon = new Taxon
        {
            dwc_TaxonID = "test-taxon",
            VernacularName = "Testfugl"
        };

        for (int id = 1; id <= 69; id++)
        {
            context.Observations.Add(new Observation
            {
                PostId = id,
                Author = id <= 65 ? peter : paul,
                Taxon = taxon,
                Text = $"PAGETEST_{id:D3}",
                TimeStamp = new DateTime(2026, 1, 1)
            });
        }

        context.SaveChanges();
    }

    // Gets a page and returns the numbers from the test observations' texts.
    private async Task<int[]> GetIds(string url)
    {
        var response = await _client.GetAsync(url);

        // The test fails if the server responds with an error code.
        response.EnsureSuccessStatusCode();

        var html = await response.Content.ReadAsStringAsync();

        // Finds e.g. PAGETEST_065 and converts 065 to the number 65.
        return Regex.Matches(html, @"PAGETEST_(\d{3})")
            .Cast<Match>()
            .Select(match => int.Parse(match.Groups[1].Value))
            .ToArray();
    }

    // Theory runs the same test for each set of InlineData.
    [Theory]
    [InlineData("/obs", 69)]
    [InlineData("/obs/Peter", 65)]
    public async Task Pages_ReturnCorrectObservationsWithoutOverlap(
        string route, int total)
    {
        // Gets four pages from the chosen timeline.
        var page1 = await GetIds($"{route}?page=1");
        var page2 = await GetIds($"{route}?page=2");
        var page3 = await GetIds($"{route}?page=3");
        var page4 = await GetIds($"{route}?page=4");

        // The first two pages must be full.
        Assert.Equal(32, page1.Length);
        Assert.Equal(32, page2.Length);

        // Page 3 contains the rest: 5 publicly or 1 for Peter.
        Assert.Equal(total - 64, page3.Length);

        // There are no observations left on page 4.
        Assert.Empty(page4);

        // Combines the results from the three pages.
        var allIds = page1.Concat(page2).Concat(page3).ToArray();

        // Distinct removes duplicates. The count must still be the total.
        Assert.Equal(total, allIds.Distinct().Count());

        // The dates are the same, so the observations must be ordered by descending id.
        // The comparison also detects missing or wrong observations.
        var expected = Enumerable.Range(1, total).Reverse().ToArray();
        Assert.Equal(expected, allIds);
    }

    [Theory]
    [InlineData("/obs")]
    [InlineData("/obs/Peter")]
    public async Task MissingPage_ReturnsSameAsPageOne(string route)
    {
        // Compares the URL without a page number to an explicit page 1.
        var defaultPage = await GetIds(route);
        var explicitPage = await GetIds($"{route}?page=1");

        Assert.Equal(explicitPage, defaultPage);
    }

    [Fact]
    public async Task AuthorTimeline_ReturnsOnlyThatAuthorsObservations()
    {
        var ids = await GetIds("/obs/Paul");

        // Paul only has these four observations.
        Assert.Equal(new[] { 69, 68, 67, 66 }, ids);

        // Therefore his second page must be empty.
        Assert.Empty(await GetIds("/obs/Paul?page=2"));
    }

    [Fact]
    public async Task UnknownAuthor_ReturnsEmptyPage()
    {
        // An author without observations must give an empty page without errors.
        Assert.Empty(await GetIds("/obs/Unknown"));
    }
}

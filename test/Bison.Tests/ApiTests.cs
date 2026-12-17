namespace Bison.Tests;

// Test data (Johan and Yuki) comes from InMemoryDb.SeedJohanAndYuki().
public class ApiTests : IClassFixture<InMemoryDb>
{
    // An HttpClient that talks directly to the in-memory app.
    private readonly HttpClient _client;

    public ApiTests(InMemoryDb db)
    {
        // Test data must go in BEFORE the app starts. Program.cs only seeds the database
        // if there are no authors and posts already.
        db.SeedJohanAndYuki();

        // CreateClient() starts the app.
        _client = db.CreateWebApp().CreateClient();
    }

    [Fact]
    public async Task PublicTimelineContainsJohansNewestObservation()
    {
        // ACT
        // Sends a GET request to the public timeline and reads the response.
        var response = await _client.GetAsync("/obs");
        var html = await response.Content.ReadAsStringAsync();

        // ASSERT
        // The page must respond OK
        response.EnsureSuccessStatusCode();

        // The HTML must contain both the author and the observation's text.
        Assert.Contains("Johan", html);
        Assert.Contains("Great Egret on the pond at the edge of town. Nests in colonies, often in trees near water.", html);
    }

    [Fact]
    public async Task PrivateTimelineContainsYukisNewestObservation()
    {
        // ACT
        // Sends a GET request to Yuki's private timeline and reads the response.
        var response = await _client.GetAsync("/obs/Yuki");
        var html = await response.Content.ReadAsStringAsync();

        // ASSERT
        // The page must respond OK
        response.EnsureSuccessStatusCode();

        // The HTML must contain both the author and the observation's text.
        Assert.Contains("Yuki", html);
        Assert.Contains("A Least Bittern resting on a sandbank. Stays within cover almost all the time.", html);
    }
}

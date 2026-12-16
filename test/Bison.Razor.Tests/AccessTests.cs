using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Bison.Razor.Tests;

// tests what a guest has access to
public class AccessTests : IClassFixture<InMemoryDb>
{
    private const string LoginPage = "/Identity/Account/Login";

    private readonly InMemoryDb _db;
    private readonly HttpClient _client;

    public AccessTests(InMemoryDb db)
    {
        // adding testdata, so program.cs won't seed its own data
        db.SeedJohanAndYuki();
        _db = db;

        _client = db.CreateWebApp().CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }); // so we can watch the guest
    }

    // method that asserts that user is sent to login page
    private static void AssertSentToLogin(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains(LoginPage, response.Headers.Location!.ToString());
    }

    // uses assertSentToLogin to assert that with these url's, the guest is sent to the login page
    [Theory]
    [InlineData("/CreateObservation")]
    [InlineData("/AboutMe")]
    [InlineData("/ForgetMe")]
    [InlineData("/MyFaves")]
    public async Task Guest_OnPageThatRequiresLogin_IsSentToLogin(string url)
    {
        var response = await _client.GetAsync(url);

        AssertSentToLogin(response);
    }

    // razor pages rejects a post without a valid token (CSRF), testing login token
    private async Task<string> GetFormTokenAsync()
    {
        var html = await _client.GetStringAsync(LoginPage);
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

        Assert.True(match.Success, "No token found on the login page");
        return match.Groups[1].Value;
    }

    // asserts that a guest is sent to login and therefore cannot like an observation
    [Fact]
    public async Task Guest_CannotLikeObservation()
    {
        // arrange
        int observationId;
        using (var context = _db.CreateContext())
        {
            observationId = context.Observations.First().PostId;
        }

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["observationId"] = observationId.ToString(),
            ["isLiked"] = "true",
            ["__RequestVerificationToken"] = await GetFormTokenAsync()
        });

        // act
        var response = await _client.PostAsync("/obs?handler=Like", form);

        // assert
        AssertSentToLogin(response);
        using var assertContext = _db.CreateContext();
        Assert.Empty(assertContext.ObservationLikes);
    }

    // tests that guest still can see public observations :)
    [Fact]
    public async Task Guest_CanSeePublicObservations()
    {
        var response = await _client.GetAsync("/obs");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Johan", await response.Content.ReadAsStringAsync());
    }
}

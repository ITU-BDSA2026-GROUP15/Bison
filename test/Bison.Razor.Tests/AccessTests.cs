using System.Net;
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
}

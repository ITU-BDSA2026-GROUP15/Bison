using Microsoft.Playwright;

namespace Bison.Web.UITests;

public class LoggedInNavigationTests : BisonPageTest
{
    // [SetUp] runs before each test. Each test gets its own browser session and therefore has to log in itself.
    [SetUp]
    public async Task LogIn()
    {
        await LogInAsync();
    }

    [Test]
    public async Task LogoutButtonIsShownWhenLoggedIn()
    {
        var logoutButton = Page.GetByRole(AriaRole.Button, new() { Name = $"Logout [{TestUserEmail}]", Exact = true });

        await Expect(logoutButton).ToBeVisibleAsync();
    }

    [Test]
    public async Task MyAndPublicObservationsLinksAreShownWhenLoggedIn()
    {
        var myObservationsLink = Page.GetByRole(AriaRole.Link, new() { Name = "My Observations", Exact = true });
        var publicLink = Page.GetByRole(AriaRole.Link, new() { Name = "Public Observations", Exact = true });

        await Expect(myObservationsLink).ToBeVisibleAsync();
        await Expect(publicLink).ToBeVisibleAsync();
    }
}

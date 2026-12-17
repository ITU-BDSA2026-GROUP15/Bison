using Microsoft.Playwright;

namespace Bison.Web.UITests;

public class LoggedOutNavigationTests : BisonPageTest
{
    [Test]
    public async Task LoginLinkIsShownWhenNotLoggedIn()
    {
        await Page.GotoAsync("/");

        // Exact = true, so the test only hits a link named exactly "Login".
        var loginLink = Page.GetByRole(AriaRole.Link, new() { Name = "Login", Exact = true });

        await Expect(loginLink).ToBeVisibleAsync();
    }

    [Test]
    public async Task PublicObservationsLinkIsShownWhenNotLoggedIn()
    {
        await Page.GotoAsync("/");

        var publicLink = Page.GetByRole(AriaRole.Link, new() { Name = "Public Observations", Exact = true });

        await Expect(publicLink).ToBeVisibleAsync();
    }

    [Test]
    public async Task MyObservationsLinkIsNotShownWhenNotLoggedIn()
    {
        await Page.GotoAsync("/");

        // Checked first, because otherwise the test would also pass on an error page without navigation.
        var loginLink = Page.GetByRole(AriaRole.Link, new() { Name = "Login", Exact = true });
        await Expect(loginLink).ToBeVisibleAsync();

        var myObservationsLink = Page.GetByRole(AriaRole.Link, new() { Name = "My Observations", Exact = true });

        await Expect(myObservationsLink).ToBeHiddenAsync();
    }
}

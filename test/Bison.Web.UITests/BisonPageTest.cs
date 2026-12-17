using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;

namespace Bison.Web.UITests;

// Shared base class for our UI tests. With BaseURL a test only needs to write
// Page.GotoAsync("/") instead of knowing the port Bison happens to run on.
public abstract class BisonPageTest : PageTest
{
    // Created by Program.cs on startup. A test can't click its way through GitHub login,
    // so we use regular login with e-mail and password.
    protected const string TestUserEmail = "edka@itu.dk";
    private const string TestUserPassword = "123456";

    public override BrowserNewContextOptions ContextOptions()
    {
        return new BrowserNewContextOptions { BaseURL = BisonServer.BaseUrl };
    }

    protected async Task LogInAsync()
    {
        await Page.GotoAsync("/Identity/Account/Login");

        await Page.GetByLabel("Email").FillAsync(TestUserEmail);
        await Page.GetByLabel("Password").FillAsync(TestUserPassword);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true }).ClickAsync();
    }
}

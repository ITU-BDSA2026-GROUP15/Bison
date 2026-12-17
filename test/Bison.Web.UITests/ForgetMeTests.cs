using Microsoft.Playwright;

namespace Bison.Web.UITests;

// End-to-end tests of "Forget me!": register, create an observation, forget the user and check the result.
//
// All UI tests share one Bison server and one database (see BisonServer). If we forgot the seed user
// edka@itu.dk, the other tests would no longer be able to log in. Therefore each test registers its own
// new user with a unique e-mail.
public class ForgetMeTests : BisonPageTest
{
    private const string Password = "forgetme123";

    [Test]
    public async Task ForgetMe_KeepObservations_ObservationShownAsDeletedUserAndUserLoggedOut()
    {
        // arrange
        var email = await RegisterNewUserAsync();
        var text = await CreateObservationAsync();

        // act
        await ForgetMeAsync(keepObservations: true);

        // assert - the user is logged out and sent to the front page.
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Login", Exact = true })).ToBeVisibleAsync();

        // The observation is still online, but is shown as "deleted user" and not as a link.
        var observation = Page.GetByRole(AriaRole.Listitem).Filter(new() { HasText = text });
        await Expect(observation).ToContainTextAsync("deleted user");
        await Expect(observation).Not.ToContainTextAsync(email);
        await Expect(observation.GetByRole(AriaRole.Link, new() { Name = "deleted user" })).ToHaveCountAsync(0);

        // The login user is deleted, so you can't log in again.
        await AssertCannotLogInAsync(email);
    }

    [Test]
    public async Task ForgetMe_DeleteObservations_ObservationIsGone()
    {
        // arrange
        var email = await RegisterNewUserAsync();
        var text = await CreateObservationAsync();

        // act - "No, delete my observations" is selected by default.
        await ForgetMeAsync(keepObservations: false);

        // assert
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Login", Exact = true })).ToBeVisibleAsync();
        await Expect(Page.GetByText(text)).ToHaveCountAsync(0);

        await AssertCannotLogInAsync(email);
    }

    // Registers a new user with a unique e-mail. RequireConfirmedAccount is false, so you are logged in immediately.
    private async Task<string> RegisterNewUserAsync()
    {
        var email = $"forgetme-{Guid.NewGuid():N}@example.test";

        await Page.GotoAsync("/Identity/Account/Register");
        await Page.GetByLabel("Email").FillAsync(email);
        // Exact, because "Password" would otherwise also match "Confirm Password".
        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync(Password);
        await Page.GetByLabel("Confirm Password").FillAsync(Password);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Register" }).ClickAsync();

        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = $"Logout [{email}]" })).ToBeVisibleAsync();
        return email;
    }

    // Creates an observation with a unique text, so the test can find exactly that one on the front page.
    private async Task<string> CreateObservationAsync()
    {
        var text = $"Forget-me test {Guid.NewGuid():N}";

        await Page.GotoAsync("/CreateObservation");
        await Page.GetByLabel("Observation").FillAsync(text);
        await Page.GetByLabel("Taxon").SelectOptionAsync(new SelectOptionValue { Label = "Fiskehejre" });
        await Page.GetByRole(AriaRole.Button, new() { Name = "Share" }).ClickAsync();

        await Expect(Page.GetByText(text)).ToBeVisibleAsync();
        return text;
    }

    // Goes from AboutMe via the red button to the confirmation page and confirms.
    private async Task ForgetMeAsync(bool keepObservations)
    {
        await Page.GotoAsync("/AboutMe");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Forget me!" }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/ForgetMe"));

        if (keepObservations)
        {
            await Page.GetByLabel("Yes, keep my observations").CheckAsync();
        }

        await Page.GetByRole(AriaRole.Button, new() { Name = "Forget me!" }).ClickAsync();
    }

    private async Task AssertCannotLogInAsync(string email)
    {
        await Page.GotoAsync("/Identity/Account/Login");
        await Page.GetByLabel("Email").FillAsync(email);
        await Page.GetByLabel("Password").FillAsync(Password);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true }).ClickAsync();

        await Expect(Page.GetByText("Invalid login attempt.")).ToBeVisibleAsync();
    }
}

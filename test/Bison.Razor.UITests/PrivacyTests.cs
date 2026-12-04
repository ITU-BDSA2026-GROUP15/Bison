using Microsoft.Playwright;

namespace Bison.Razor.UITests;

// Tjekker, at en brugers e-mail ikke er synlig for andre: hverken som forfatternavn eller i links.
// Testen registrerer sin egen bruger, så den ikke afhænger af seed-brugerne (se ForgetMeTests).
public class PrivacyTests : BisonPageTest
{
    private const string Password = "privacy123";

    [Test]
    public async Task EmailIsNotShownOnPublicPages()
    {
        // arrange - en ny bruger, hvis e-mail starter med "priv", så visningsnavnet bliver "priv".
        var email = $"privacy-{Guid.NewGuid():N}@example.test";
        var text = $"Privacy test {Guid.NewGuid():N}";

        await Page.GotoAsync("/Identity/Account/Register");
        await Page.GetByLabel("Email").FillAsync(email);
        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync(Password);
        await Page.GetByLabel("Confirm Password").FillAsync(Password);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Register" }).ClickAsync();

        await Page.GotoAsync("/CreateObservation");
        await Page.GetByLabel("Observation").FillAsync(text);
        await Page.GetByLabel("Taxon").SelectOptionAsync(new SelectOptionValue { Label = "Fiskehejre" });
        await Page.GetByRole(AriaRole.Button, new() { Name = "Share" }).ClickAsync();

        // Log ud, så vi ser siderne som en fremmed.
        await Page.GetByRole(AriaRole.Button, new() { Name = $"Logout [{email}]" }).ClickAsync();

        // act
        await Page.GotoAsync("/");

        // assert - observationen vises med det korte navn og ikke med e-mailen.
        var observation = Page.GetByRole(AriaRole.Listitem).Filter(new() { HasText = text });
        await Expect(observation).ToContainTextAsync("priv");
        await Expect(observation).Not.ToContainTextAsync(email);

        // Forfatterlinket peger på /obs/{authorId} og ikke på e-mailen.
        var authorLink = observation.GetByRole(AriaRole.Link, new() { Name = "priv", Exact = true });
        await Expect(authorLink).ToHaveAttributeAsync("href", new System.Text.RegularExpressions.Regex(@"^/obs/\d+$"));

        // Hele siden (tekst og HTML, inkl. alle links) indeholder ikke e-mailen.
        Assert.That(await Page.ContentAsync(), Does.Not.Contain(email));

        // Det samme gælder forfatterens tidslinje.
        await authorLink.ClickAsync();
        await Expect(Page.GetByText(text)).ToBeVisibleAsync();
        Assert.That(await Page.ContentAsync(), Does.Not.Contain(email));
    }
}

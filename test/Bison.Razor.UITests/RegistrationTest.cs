using Microsoft.Playwright; 
// microsoft.playwright package is required for this code to work, since it provides the necessary classes and methods for browser automation and testing.
//microsoft.playwright is a library that allows developers to automate web browsers for testing purposes. It provides a high-level API for interacting with web pages, simulating user actions, and verifying expected behavior. In this code, it is used to create a test class for registration functionality in a web application.


namespace Bison.Razor.UITests;


public class RegistrationTest : BisonPageTest
{
    [Test]
    public async Task RegisteredUserCanLogInAgainAfterRegistration()
    {
        // Arrange
        var email = $"test-{Guid.NewGuid():N}@example.com";

        const String password = "RegistrationTest1234";

        var logoutButton = Page.GetByRole(AriaRole.Button, new()
        {
            Name = $"Logout[{email}]",
         
            Exact = true

        });
        // Act

        await Page.GotoAsync("/Identity/Account/Register");
        await Page.GetByLabel("Email").FillAsync(email);
        await Page.GetByLabel("Password").FillAsync(password);
        await Page.GetByLabel("Confirm password").FillAsync(password);
    
        await Page.GetByRole(AriaRole.Button, new() 
        {   
            Name = $"Logout[{email}]",
            Exact = true 

        }).ClickAsync();

        await Expect(logoutButton).ToBeVisibleAsync();
        await Page.Context.ClearCookiesAsync();

        await Page.GoToAsync("/Identity/Account/Login");
        await Expect(logoutButton).ToHaveCountAsync(0);
        await Page.GetByLabel("Email").FillAsync("email", new()
        {
            Exact = true, 

        }).FillAsync(email);
        await Page.GetByLabel("Password").FillAsync("password", new()
        {
            exact = true,

        }).FillAsync(password);

        await Page.GetByRole(AriaRole.Button, new()
        {
            Name = $"Log in",
            Exact = true
        }).ClickAsync();

        await LogoutButton.ToBeVisibleAsync();

    }
    



}
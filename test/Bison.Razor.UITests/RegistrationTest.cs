using Microsoft.Playwright; 
// microsoft.playwright package is required for this code to work, since it provides the necessary classes and methods for browser automation and testing.
//microsoft.playwright is a library that allows developers to automate web browsers for testing purposes. It provides a high-level API for interacting with web pages, simulating user actions, and verifying expected behavior. In this code, it is used to create a test class for registration functionality in a web application.


namespace Bison.Razor.UITests;


public class RegistrationTest : BisonPageTest
{
    //This test below verifies that a new user can register and then sign in again
    // with the same email and password after clearing the browser cookies.
    [Test]
    public async Task RegisteredUserCanLogInAgainAfterRegistration()
    {
        // Arrange

        // Use a unique email so the test can run repeatedly without reusing an existing account.
        // Create unique credentials for the test user.
        var email = $"test-{Guid.NewGuid():N}@example.com";

        const String password = "RegistrationTest1234";

        // The logout button contains the user's email, so it confirms which account is signed in.
        var logoutButton = Page.GetByRole(AriaRole.Button, new()
        {
            Name = $"Logout [{email}]",
            Exact = true
        });
        // Act

        // Open the registration page and fill in the form.
        await Page.GotoAsync("/Identity/Account/Register");
        await Page.GetByLabel("Email").FillAsync(email);
        await Page.GetByLabel("Password", new()
        {
            Exact = true
        }
        
        ).FillAsync(password);
        await Page.GetByLabel("Confirm password").FillAsync(password);
        
        // Submit the form to create the account.
        await Page.GetByRole(AriaRole.Button, new() 
        {   
            Name = "Register",
            Exact = true 

        }).ClickAsync();

        // Confirm that registering also signs the new user in.
        await Expect(logoutButton).ToBeVisibleAsync();

        // Clear the session cookie so the user has to sign in again with the saved credentials.
        await Page.Context.ClearCookiesAsync();

        // Open the login page and enter the same email and password.
        await Page.GotoAsync("/Identity/Account/Login");
        await Expect(logoutButton).ToHaveCountAsync(0);
        await Page.GetByLabel("Email", new()
        {
            Exact = true, 

        }).FillAsync(email);
        await Page.GetByLabel("Password", new()
        {
            Exact = true,

        }).FillAsync(password);

        // Submit the login form.
        await Page.GetByRole(AriaRole.Button, new()
        {
            Name = "Log in",
            Exact = true
        }).ClickAsync();

        // Confirm that the same account can sign in again after the original session was cleared.
        await Expect(logoutButton).ToBeVisibleAsync();

    }
    



}
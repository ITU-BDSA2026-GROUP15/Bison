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
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }); // so the guest is not immeadiately sent to the login page
    }
}

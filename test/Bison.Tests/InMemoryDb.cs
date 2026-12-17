using Bison.Core.Models;
using Bison.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore; 
using Bison.Web;                                       
using Microsoft.AspNetCore.Mvc.Testing;                   
using Microsoft.AspNetCore.TestHost;                      
using Microsoft.Extensions.DependencyInjection;           
using Microsoft.Extensions.DependencyInjection.Extensions; 

namespace Bison.Tests;

public class InMemoryDb : IDisposable
{
    private readonly SqliteConnection _connection;
    private WebApplicationFactory<Program>? _webApp;
    public DbContextOptions<BisonDBContext> Options { get; }

    public InMemoryDb()
    {
        // The database only exists as long as this connection is open.
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        // We give EF the connection itself, so all contexts share the same database.
        Options = new DbContextOptionsBuilder<BisonDBContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = CreateContext();
        context.Database.Migrate(); // same schema as the real app
    }

    public BisonDBContext CreateContext() => new BisonDBContext(Options);

    // Shared test data for ApiTests and IntegrationTests: Johan and Yuki with one observation each.
    // If the texts here are changed, the asserts in both test classes must be updated too.
    // Must be called BEFORE CreateWebApp(), otherwise Program.cs seeds its own data.
    public void SeedJohanAndYuki()
    {
        using var context = CreateContext();

        // The fixture is shared by all tests in a class, but the constructor runs for each test.
        // Therefore we only seed if the database is empty.
        if (context.Authors.Any()) return;

        var johan = new Author
        {
            Name = "Johan",
            Email = "johan@example.test"
        };

        var yuki = new Author
        {
            Name = "Yuki",
            Email = "yuki@example.test"
        };

        var taxon = new Taxon
        {
            dwc_TaxonID = "test-taxon",
            VernacularName = "Testfugl"
        };

        context.Observations.AddRange(
            new Observation
            {
                Author = johan,
                Taxon = taxon,
                Text = "Great Egret on the pond at the edge of town. Nests in colonies, often in trees near water.",
                TimeStamp = new DateTime(2026, 1, 2, 12, 0, 0)
            },
            new Observation
            {
                Author = yuki,
                Taxon = taxon,
                Text = "A Least Bittern resting on a sandbank. Stays within cover almost all the time.",
                TimeStamp = new DateTime(2026, 1, 1, 12, 0, 0)
            });

        context.SaveChanges();
    }

    // Starts the webapp in-memory. Needed to make ApiTests.cs and PaginationTests.cs independent of outdated helper classes
   public WebApplicationFactory<Program> CreateWebApp()
    {
        // ??= means: only create a new one if we don't already have one.
        _webApp ??= new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                // Remove the app's own database registration
                services.RemoveAll<BisonDBContext>();
                services.RemoveAll<DbContextOptions<BisonDBContext>>();

                // register a database that uses our open in-memory connection.
                services.AddDbContext<BisonDBContext>(o => o.UseSqlite(_connection));
            }));

        return _webApp;
    }

    public void Dispose()
    {
        // ? means: only call Dispose if a webapp was actually created.
        // Not all tests build a webapp, so it is necessary to not crash tests
        _webApp?.Dispose();
        _connection.Dispose();
    }
}
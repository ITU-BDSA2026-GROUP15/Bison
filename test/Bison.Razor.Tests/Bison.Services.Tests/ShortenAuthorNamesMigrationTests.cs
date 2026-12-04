using Bison.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Bison.Razor.Tests;

// Tester den håndskrevne SQL i migrationen ShortenAuthorNames:
// forfattere med login, hvis navn er en e-mail, skal have samme korte navn som DisplayName.FromEmail giver.
public class ShortenAuthorNamesMigrationTests
{
    private const string MigrationBefore = "20261204102111_LinkAuthorToUser";

    [Fact]
    public void ShortenAuthorNames_ShortensEmailNamesOfUsersOnly()
    {
        // arrange - en database, der står på migrationen FØR ShortenAuthorNames.
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<BisonDBContext>().UseSqlite(connection).Options;
        using var context = new BisonDBContext(options);
        var migrator = context.GetService<IMigrator>();
        migrator.Migrate(MigrationBefore);

        // Tre brugere med forfattere + en seed-forfatter uden login.
        context.Database.ExecuteSqlRaw(
            """
            INSERT INTO AspNetUsers (Id, UserName, Email, EmailConfirmed, PhoneNumberConfirmed,
                                     TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            VALUES ('u1', 'jona.b@itu.dk', 'jona.b@itu.dk', 0, 0, 0, 0, 0),
                   ('u2', 'ab@itu.dk', 'ab@itu.dk', 0, 0, 0, 0, 0),
                   ('u3', 'githubuser', 'gh@example.test', 0, 0, 0, 0, 0);
            INSERT INTO Authors (Name, Email, UserId) VALUES ('jona.b@itu.dk', 'jona.b@itu.dk', 'u1');
            INSERT INTO Authors (Name, Email, UserId) VALUES ('ab@itu.dk', 'ab@itu.dk', 'u2');
            INSERT INTO Authors (Name, Email, UserId) VALUES ('githubuser', 'gh@example.test', 'u3');
            INSERT INTO Authors (Name, Email, UserId) VALUES ('Roger Histand', 'roger@example.test', NULL);
            """);

        // act
        migrator.Migrate();

        // assert
        var names = context.Authors
            .AsNoTracking()
            .OrderBy(a => a.AuthorId)
            .Select(a => a.Name)
            .ToList();

        Assert.Equal(new[] { "jona", "ab", "githubuser", "Roger Histand" }, names);

        // SQL'en og C#-reglen skal give samme resultat.
        Assert.Equal(Bison.Core.DisplayName.FromEmail("jona.b@itu.dk"), names[0]);
        Assert.Equal(Bison.Core.DisplayName.FromEmail("ab@itu.dk"), names[1]);
    }
}

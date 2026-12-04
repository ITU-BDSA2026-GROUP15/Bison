using Bison.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Bison.Razor.Tests;

// Tester den håndskrevne SQL i migrationen LinkAuthorToUser:
// eksisterende forfattere skal kobles til den login-bruger, hvis UserName er lig Author.Name.
public class LinkAuthorToUserMigrationTests
{
    private const string MigrationBefore = "20261204085928_AddPostSoftDeleteAndOptionalAuthor";
    private const string MigrationUnderTest = "20261204102111_LinkAuthorToUser";

    [Fact]
    public void LinkAuthorToUser_LinksExistingAuthorWithMatchingUserName()
    {
        // arrange - en database, der står på migrationen FØR LinkAuthorToUser.
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<BisonDBContext>().UseSqlite(connection).Options;
        using var context = new BisonDBContext(options);
        var migrator = context.GetService<IMigrator>();
        migrator.Migrate(MigrationBefore);

        // Data som de så ud før: en registreret bruger med en forfatter (Name = UserName)
        // og en seed-forfatter uden login.
        context.Database.ExecuteSqlRaw(
            """
            INSERT INTO AspNetUsers (Id, UserName, Email, EmailConfirmed, PhoneNumberConfirmed,
                                     TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            VALUES ('user-1', 'jona@itu.dk', 'jona@itu.dk', 0, 0, 0, 0, 0);
            INSERT INTO Authors (Name, Email) VALUES ('jona@itu.dk', 'jona@itu.dk');
            INSERT INTO Authors (Name, Email) VALUES ('Roger Histand', 'roger@example.test');
            """);

        // act - kør kun frem til LinkAuthorToUser (senere migrationer, fx ShortenAuthorNames, ændrer navnene).
        migrator.Migrate(MigrationUnderTest);

        // assert
        var userIds = context.Authors
            .AsNoTracking()
            .ToDictionary(a => a.Name, a => a.UserId);

        Assert.Equal("user-1", userIds["jona@itu.dk"]);
        Assert.Null(userIds["Roger Histand"]);
    }
}

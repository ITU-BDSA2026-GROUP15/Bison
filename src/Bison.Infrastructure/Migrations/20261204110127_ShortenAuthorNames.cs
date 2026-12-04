using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bison.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ShortenAuthorNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Håndskrevet SQL (ingen skemaændring): eksisterende brugeres forfatternavn var deres e-mail.
            // Forkort det til højst 4 tegn før @, samme regel som Bison.Core.DisplayName.FromEmail.
            // Kun forfattere med login (UserId) og et navn med @ røres. Seed-forfattere har ingen UserId.
            migrationBuilder.Sql(
                """
                UPDATE Authors
                SET Name = CASE
                    WHEN instr(Name, '@') = 1 THEN 'user'
                    ELSE substr(Name, 1, min(4, instr(Name, '@') - 1))
                END
                WHERE UserId IS NOT NULL AND instr(Name, '@') > 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Gendan det gamle navn (brugerens UserName, dvs. e-mailen) fra login-brugeren.
            migrationBuilder.Sql(
                """
                UPDATE Authors
                SET Name = (SELECT u.UserName FROM AspNetUsers u WHERE u.Id = Authors.UserId)
                WHERE UserId IS NOT NULL;
                """);
        }
    }
}

using Bison.Core.Models;
using Bison.Infrastructure.Data;
using Bison.Infrastructure.Repositories;
using Bison.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace Bison.Razor.Tests;

// Integrationstests af "Forget me!"-logikken i UserActivityService.ForgetUser.
// De kører mod en rigtig SQLite-database (InMemoryDb), så de også tester query filteret og SaveChanges-transaktionen.
// Hver test laver sin egen InMemoryDb, så testene ikke påvirker hinanden.
public class ForgetUserIntegrationTests
{
    // Testdata: Johan (brugeren der glemmes) og Yuki (en anden bruger).
    // Johan har én observation, én comment og én proposal på Yukis observation.
    // Yuki har én observation og én comment på Johans observation.
    private static void Seed(BisonDBContext context)
    {
        // Forfattere er koblet til login-brugere via UserId (fremmednøgle), så brugerne skal findes i databasen.
        context.Users.AddRange(
            new ApplicationUser { Id = "johan-id", UserName = "johan@example.test" },
            new ApplicationUser { Id = "yuki-id", UserName = "yuki@example.test" });

        var johan = new Author { Name = "Johan", Email = "johan@example.test", UserId = "johan-id" };
        var yuki = new Author { Name = "Yuki", Email = "yuki@example.test", UserId = "yuki-id" };
        var taxon = new Taxon { dwc_TaxonID = "test-taxon", VernacularName = "Testfugl" };

        var johansObservation = new Observation
        {
            Author = johan, Taxon = taxon, Text = "Johans observation", TimeStamp = new DateTime(2026, 1, 1)
        };
        var yukisObservation = new Observation
        {
            Author = yuki, Taxon = taxon, Text = "Yukis observation", TimeStamp = new DateTime(2026, 1, 2)
        };

        context.Observations.AddRange(johansObservation, yukisObservation);
        context.Comments.AddRange(
            new Comment { Author = johan, Observation = yukisObservation, Text = "Johans comment", TimeStamp = new DateTime(2026, 1, 3) },
            new Comment { Author = yuki, Observation = johansObservation, Text = "Yukis comment", TimeStamp = new DateTime(2026, 1, 4) });
        context.Proposals.Add(
            new Proposal { Author = johan, Observation = yukisObservation, Taxon = taxon, Text = "Johans proposal", TimeStamp = new DateTime(2026, 1, 5) });

        context.SaveChanges();
    }

    // Kører ForgetUser i sin egen context, så vi bagefter læser frisk fra databasen.
    private static void Forget(InMemoryDb db, string userId, bool keepObservations)
    {
        using var context = db.CreateContext();
        new UserActivityService(context).ForgetUser(userId, keepObservations);
    }

    [Fact]
    public void ForgetUser_KeepObservations_ObservationStaysOnlineAsDeletedUser()
    {
        // arrange
        using var db = new InMemoryDb();
        using (var context = db.CreateContext()) Seed(context);

        // act
        Forget(db, "johan-id", keepObservations: true);

        // assert
        using var assertContext = db.CreateContext();
        var observation = assertContext.Observations
            .Include(o => o.Author)
            .Single(o => o.Text == "Johans observation");

        Assert.Null(observation.Author);
        Assert.Equal(DtoMapper.DeletedUserName, DtoMapper.ToObservationDto(observation).AuthorName);
        Assert.True(DtoMapper.ToObservationDto(observation).IsAuthorDeleted);

        // Yukis comment på observationen er der stadig, fordi observationen er online.
        Assert.Contains(assertContext.Comments, c => c.Text == "Yukis comment");
    }

    [Fact]
    public void ForgetUser_DeleteObservations_ObservationAndItsCommentsAreHidden()
    {
        // arrange
        using var db = new InMemoryDb();
        using (var context = db.CreateContext()) Seed(context);

        // act
        Forget(db, "johan-id", keepObservations: false);

        // assert - query filteret skjuler de soft-deletede posts.
        using var assertContext = db.CreateContext();
        Assert.DoesNotContain(assertContext.Observations, o => o.Text == "Johans observation");
        Assert.DoesNotContain(assertContext.Comments, c => c.Text == "Yukis comment");

        // Rækken findes stadig i databasen (soft delete), men er markeret som slettet og uden forfatter.
        var deleted = assertContext.Observations
            .IgnoreQueryFilters()
            .Single(o => o.Text == "Johans observation");
        Assert.True(deleted.IsDeleted);
        Assert.Null(deleted.AuthorId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ForgetUser_AlwaysRemovesPersonalDataCommentsAndProposals(bool keepObservations)
    {
        // arrange
        using var db = new InMemoryDb();
        using (var context = db.CreateContext()) Seed(context);

        // act
        Forget(db, "johan-id", keepObservations);

        // assert
        using var assertContext = db.CreateContext();

        // Navn og e-mail er slettet rigtigt (ikke kun skjult).
        Assert.DoesNotContain(assertContext.Authors, a => a.Name == "Johan");

        // Johans comment og proposal er skjult.
        Assert.DoesNotContain(assertContext.Comments, c => c.Text == "Johans comment");
        Assert.DoesNotContain(assertContext.Proposals, p => p.Text == "Johans proposal");

        // Yuki og Yukis observation er ikke påvirket.
        Assert.Contains(assertContext.Authors, a => a.Name == "Yuki");
        Assert.Contains(assertContext.Observations, o => o.Text == "Yukis observation");
    }

    [Fact]
    public void ForgetUser_UnknownUser_ChangesNothing()
    {
        // arrange
        using var db = new InMemoryDb();
        using (var context = db.CreateContext()) Seed(context);

        // act - en bruger, der aldrig har skrevet noget, har ingen Author-række.
        Forget(db, "ukendt-id", keepObservations: false);

        // assert
        using var assertContext = db.CreateContext();
        Assert.Equal(2, assertContext.Authors.Count());
        Assert.Equal(5, assertContext.Posts.Count());
    }

    [Fact]
    public void ForgetUser_OtherUserWithSameName_IsNotAffected()
    {
        // arrange - en anden login-bruger, hvis forfatter også hedder "Johan".
        // Før koblingen var på id, ville ForgetUser have ramt begge.
        using var db = new InMemoryDb();
        using (var context = db.CreateContext())
        {
            Seed(context);
            context.Users.Add(new ApplicationUser { Id = "johan2-id", UserName = "johan2@example.test" });
            var otherJohan = new Author { Name = "Johan", Email = "johan2@example.test", UserId = "johan2-id" };
            context.Observations.Add(new Observation
            {
                Author = otherJohan,
                Taxon = context.Taxons.Single(),
                Text = "Den anden Johans observation",
                TimeStamp = new DateTime(2026, 1, 6)
            });
            context.SaveChanges();
        }

        // act
        Forget(db, "johan-id", keepObservations: false);

        // assert - den anden Johan og hans observation er urørte.
        using var assertContext = db.CreateContext();
        Assert.Contains(assertContext.Authors, a => a.UserId == "johan2-id");
        Assert.Contains(assertContext.Observations, o => o.Text == "Den anden Johans observation");
    }
}

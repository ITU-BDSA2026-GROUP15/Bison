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
        var johan = new Author { Name = "Johan", Email = "johan@example.test" };
        var yuki = new Author { Name = "Yuki", Email = "yuki@example.test" };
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
    private static void Forget(InMemoryDb db, string email, bool keepObservations)
    {
        using var context = db.CreateContext();
        new UserActivityService(context).ForgetUser(email, keepObservations);
    }

    [Fact]
    public void ForgetUser_KeepObservations_ObservationStaysOnlineAsDeletedUser()
    {
        // arrange
        using var db = new InMemoryDb();
        using (var context = db.CreateContext()) Seed(context);

        // act
        Forget(db, "johan@example.test", keepObservations: true);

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
        Forget(db, "johan@example.test", keepObservations: false);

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
        Forget(db, "johan@example.test", keepObservations);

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
        Forget(db, "Ukendt", keepObservations: false);

        // assert
        using var assertContext = db.CreateContext();
        Assert.Equal(2, assertContext.Authors.Count());
        Assert.Equal(5, assertContext.Posts.Count());
    }

    [Fact]
    public void ForgetUser_TwoAuthorsSameName_OnlyRemovesTheOneWithThatEmail()
    {
        // arrange: to "Line" med forskellig e-mail, hver med en observation
        using var db = new InMemoryDb();
        using (var context = db.CreateContext())
        {
            var taxon = new Taxon { dwc_TaxonID = "test-taxon", VernacularName = "Testfugl" };
            context.Observations.AddRange(
                new Observation { Author = new Author { Name = "Line", Email = "line1@test.dk" }, Taxon = taxon, Text = "fra Line1", TimeStamp = new DateTime(2026, 1, 1) },
                new Observation { Author = new Author { Name = "Line", Email = "line2@test.dk" }, Taxon = taxon, Text = "fra Line2", TimeStamp = new DateTime(2026, 1, 2) });
            context.SaveChanges();
        }

        // act
        Forget(db, "line1@test.dk", keepObservations: false);

        // assert: kun Line2 er tilbage, og hendes observation er urørt
        using var assertContext = db.CreateContext();
        var remaining = Assert.Single(assertContext.Authors.ToList());
        Assert.Equal("line2@test.dk", remaining.Email);
        Assert.Contains(assertContext.Observations, o => o.Text == "fra Line2");
        Assert.DoesNotContain(assertContext.Observations, o => o.Text == "fra Line1");
    }

    [Fact]
    public void ForgetUser_EmptyEmail_ChangesNothing()
    {
        using var db = new InMemoryDb();
        using (var context = db.CreateContext()) Seed(context);

        Forget(db, "", keepObservations: false);

        using var assertContext = db.CreateContext();
        Assert.Equal(2, assertContext.Authors.Count());
        Assert.Equal(5, assertContext.Posts.Count());
    }
}

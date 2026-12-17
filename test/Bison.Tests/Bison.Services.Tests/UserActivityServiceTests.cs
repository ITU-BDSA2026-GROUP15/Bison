using Bison.Core.Models;
using Bison.Infrastructure.Data;
using Bison.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Bison.Tests;
public class UserActivityServiceTests : IDisposable
{
    // Each test gets its own empty database, because xUnit creates a new instance per test.
    private readonly InMemoryDb _db = new();

    public void Dispose() => _db.Dispose();

    // ---------- Helper methods (create test data) ----------

    private static Author NewAuthor(string name, string email)
        => new Author { Name = name, Email = email };

    // Each observation gets its own Taxon with a unique ID, so they don't overlap
    private static Observation AddObservation(BisonDBContext ctx, Author author, string text, DateTime? time = null)
    {
        var obs = new Observation
        {
            Author = author,
            Taxon = new Taxon { dwc_TaxonID = Guid.NewGuid().ToString(), VernacularName = "Testfugl" },
            Text = text,
            TimeStamp = time ?? new DateTime(2026, 1, 1)
        };
        ctx.Observations.Add(obs);
        return obs;
    }

    private static Comment AddComment(BisonDBContext ctx, Author author, Observation obs, string text)
    {
        var comment = new Comment { Author = author, Observation = obs, Text = text, TimeStamp = new DateTime(2026, 1, 2) };
        ctx.Comments.Add(comment);
        return comment;
    }

    private static Proposal AddProposal(BisonDBContext ctx, Author author, Observation obs, string text)
    {
        var proposal = new Proposal
        {
            Author = author,
            Observation = obs,
            Taxon = obs.Taxon,
            Text = text,
            TimeStamp = new DateTime(2026, 1, 2)
        };
        ctx.Proposals.Add(proposal);
        return proposal;
    }

    [Fact]
    public void GetObservationsByEmail_TwoAuthorsSameName_OnlyReturnsOwn()
    {
        // Arrange: create data with one context
        using (var context = _db.CreateContext())
        {
            AddObservation(context, NewAuthor("Line", "Line1@test.dk"), "fra Line1");
            AddObservation(context, NewAuthor("Line", "Line2@test.dk"), "fra Line2");
            context.SaveChanges();
            context.SaveChanges();
        }

        // Act
        using var testContext = _db.CreateContext();
        var result = new UserActivityService(testContext).GetObservationsByEmail("Line1@test.dk");
        // Assert
        var single = Assert.Single(result);
        Assert.Equal("fra Line1", single.Text);
    }

     [Fact]
    public void GetCommentsByEmail_TwoAuthorsSameName_OnlyReturnsOwn()
    {
        using (var context = _db.CreateContext())
        {
            // The comments must belong to an observation written by a third author.
            var obs = AddObservation(context, NewAuthor("Julemanden", "julemanden@test.dk"), "Jeg så 10 rensdyr flyve væk");
            AddComment(context, NewAuthor("Line", "line1@test.dk"), obs, "fra Line1");
            AddComment(context, NewAuthor("Line", "line2@test.dk"), obs, "fra Line2");
            context.SaveChanges();
        }

        using var testCtx = _db.CreateContext();
        var result = new UserActivityService(testCtx).GetCommentsByEmail("line1@test.dk");

        var single = Assert.Single(result);
        Assert.Equal("fra Line1", single.Text);
    }

    [Fact]
    public void GetProposalsByEmail_TwoAuthorsSameName_OnlyReturnsOwn()
    {
        using (var context = _db.CreateContext())
        {
            var obs = AddObservation(context, NewAuthor("Julemanden", "Julemanden@test.dk"), "Jeg så 10 rensdyr flyve væk");
            AddProposal(context, NewAuthor("Line", "line1@test.dk"), obs, "fra Line1");
            AddProposal(context, NewAuthor("Line", "line2@test.dk"), obs, "fra Line2");
            context.SaveChanges();
        }

        using var testCtx = _db.CreateContext();
        var result = new UserActivityService(testCtx).GetProposalsByEmail("line1@test.dk");

        var single = Assert.Single(result);
        Assert.Equal("fra Line1", single.Text);
    }

    // Edge case: unknown e-mail gives an empty list, not an error.
    [Fact]
    public void GetObservationsByEmail_UnknownEmail_ReturnsEmptyList()
    {
        using (var ctx = _db.CreateContext())
        {
            AddObservation(ctx, NewAuthor("Line", "line1@test.dk"), "fra Line1");
            ctx.SaveChanges();
        }

        using var testCtx = _db.CreateContext();
        var result = new UserActivityService(testCtx).GetObservationsByEmail("findes-ikke@test.dk");

        Assert.Empty(result);
    }

    // The newest observation must come first.
    [Fact]
    public void GetObservationsByEmail_ReturnsNewestFirst()
    {
        using (var ctx = _db.CreateContext())
        {
            var line = NewAuthor("Line", "line1@test.dk");
            AddObservation(ctx, line, "gammel", new DateTime(2026, 1, 1));
            AddObservation(ctx, line, "ny", new DateTime(2026, 1, 5));
            ctx.SaveChanges();
        }

        using var testCtx = _db.CreateContext();
        var result = new UserActivityService(testCtx).GetObservationsByEmail("line1@test.dk");

        Assert.Equal(2, result.Count);
        Assert.Equal("ny", result[0].Text);
        Assert.Equal("gammel", result[1].Text);
    }

    [Fact]
    public void GetObservationsByEmail_DoesNotReturnDeletedPosts()
    {
        using (var ctx = _db.CreateContext())
        {
            var line = NewAuthor("Line", "line1@test.dk");
            AddObservation(ctx, line, "synlig");
            AddObservation(ctx, line, "slettet").IsDeleted = true;
            ctx.SaveChanges();
        }

        using var testCtx = _db.CreateContext();
        var result = new UserActivityService(testCtx).GetObservationsByEmail("line1@test.dk");

        var single = Assert.Single(result);
        Assert.Equal("synlig", single.Text);
    }
}
using Bison.Core.Models;
using Bison.Infrastructure.Data;
using Bison.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Bison.Razor.Tests;
public class UserActivityServiceTests : IDisposable
{
    // Hver test får sin egen tomme database, fordi xUnit laver en ny instans pr. test.
    private readonly InMemoryDb _db = new();

    public void Dispose() => _db.Dispose();

    // ---------- Hjælpemetoder (opretter testdata) ----------

    private static Author NewAuthor(string name, string email)
        => new Author { Name = name, Email = email };

    // Hver observation får sin egen Taxon med unikt ID, så de ikke støder ind i hinanden.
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

    // GÆT: tilpas efter din Proposal-klasse (se ProposalTests.cs)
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
        // Arrange: opret data med en context
        using (var context = _db.CreateContext())
        {
            // TODO: to Author med samme Name, forskellig Email,
            //       hver med en Observation (kopier mønstret fra SeedJohanAndYuki)

            var Line1 = new Author { Name = "Line", Email = "Line1@test.dk" };
            var Line2= new Author { Name = "Line", Email = "Line2@test.dk" };
            _context.Add(new Comment { Author = Line1, Text = "fra Line1" });
            _context.Add(new Comment { Author = Line2, Text = "fra Line2" });
            _context.SaveChanges();
            context.SaveChanges();
        }

        // Act
        using var testContext = _db.CreateContext();
        var service = new UserActivityService(testContext);
        var result = _service.GetCommentsByEmail("Line1@test.dk");
        // Assert
        var single = Assert.Single(result);
        Assert.Equal("fra Line1", single.Text);
    }
}
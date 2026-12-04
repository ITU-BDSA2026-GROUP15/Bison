using Bison.Core;

namespace Bison.Razor.Tests;

// Unit tests af DisplayName.FromEmail. Ren logik uden database eller andre afhængigheder.
public class DisplayNameTests
{
    [Theory]
    [InlineData("jona.b@itu.dk", "jona")]       // længere end 4 tegn før @ -> første 4
    [InlineData("edka@itu.dk", "edka")]         // præcis 4 tegn
    [InlineData("ab@itu.dk", "ab")]             // kortere end 4: domænet må ikke komme med
    [InlineData("  jonas@itu.dk  ", "jona")]    // mellemrum omkring ignoreres
    [InlineData("githubuser", "gith")]          // ingen @ (fx GitHub-brugernavn)
    public void FromEmail_ReturnsAtMostFourCharactersBeforeAt(string email, string expected)
    {
        Assert.Equal(expected, DisplayName.FromEmail(email));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("@itu.dk")]                     // intet før @
    public void FromEmail_NothingToUse_ReturnsFallback(string? email)
    {
        Assert.Equal(DisplayName.Fallback, DisplayName.FromEmail(email));
    }

    [Fact]
    public void FromEmail_NeverContainsAt()
    {
        Assert.DoesNotContain("@", DisplayName.FromEmail("a@b.dk"));
    }
}

namespace Bison.Core;

// Laver det offentlige visningsnavn for en forfatter, så e-mailen aldrig vises for andre brugere.
public static class DisplayName
{
    // Højst så mange tegn fra e-mailen bruges i navnet.
    public const int MaxLength = 4;

    // Bruges, hvis der ikke er noget at lave et navn ud fra.
    public const string Fallback = "user";

    // Tager tegnene før @ (højst 4), fx "jona.b@itu.dk" -> "jona" og "ab@itu.dk" -> "ab".
    // Kun delen før @ bruges, så domænet ikke afsløres ("ab@itu.dk" må ikke blive til "ab@i").
    // Uden @ (fx et GitHub-brugernavn) bruges de første 4 tegn af hele teksten.
    // OBS: Migrationen ShortenAuthorNames gør det samme i SQL. Ændres reglen her, skal den også ændres der.
    public static string FromEmail(string? email)
    {
        var text = (email ?? "").Trim();

        var at = text.IndexOf('@');
        var localPart = at >= 0 ? text[..at] : text;

        if (localPart.Length == 0)
            return Fallback;

        return localPart.Length <= MaxLength ? localPart : localPart[..MaxLength];
    }
}

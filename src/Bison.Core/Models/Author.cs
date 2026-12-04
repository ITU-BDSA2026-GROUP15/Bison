namespace Bison.Core.Models;
//ovenstående bruges til at fortælle hvor denne klasse hører til, at det er taxon fra denne klasse! (meget vigtig!)

// Represents an author and the posts they have written.
public class Author {
    //maybe should be small ID??!
    public int AuthorId{ get; set;}
    public string Name{ get;  set; } = string.Empty;
    public string Email{ get;  set; } = string.Empty;

    // Id på den login-bruger (ApplicationUser), forfatteren tilhører.
    // Bruges til at koble bruger og forfatter i stedet for navnet, så Name kan være et kort,
    // ikke-unikt visningsnavn uden e-mail. Null for seed-forfattere, der ikke har et login.
    public string? UserId { get; set; }


    // Contains the author's observations, comments, and proposals.
    public ICollection<Post> Posts{ get; set;} = new List<Post>();

}

namespace Bison.Core.Models;

// Represents an author and the posts they have written.
public class Author {
    public int AuthorId{ get; set;}
    public string Name{ get;  set; } = string.Empty;
    public string Email{ get;  set; } = string.Empty;


    // Contains the author's observations, comments, and proposals.
    public ICollection<Post> Posts{ get; set;} = new List<Post>();

}

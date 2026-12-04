namespace Bison.Core.Models;

// Fælles egenskaber for observations, comments & proposals.

// abstract so we can not make just a "post" but an Observation, Comment or Proposal
public abstract class Post {

    public int PostId { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime TimeStamp { get; set; }

    // Identifies the author who wrote this post.
    // Nullable, så en post kan kobles fra forfatteren, når brugeren bruger "Forget me!".
    // Null betyder, at posten vises som "deleted user".
    public int? AuthorId { get; set; }
    // Reference to the author who wrote this post. Null hvis forfatteren er glemt.
    public Author? Author { get; set; }

    // Soft delete (Lock, afsnit 12.4.4): i stedet for at slette rækken markerer vi den som slettet.
    // Et filter i BisonDBContext sørger for, at slettede posts aldrig hentes.
    public bool IsDeleted { get; set; }
}

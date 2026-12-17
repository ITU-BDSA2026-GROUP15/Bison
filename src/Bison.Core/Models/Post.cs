namespace Bison.Core.Models;

// Shared properties for observations, comments & proposals.

// abstract so we can not make just a "post" but an Observation, Comment or Proposal
public abstract class Post {

    public int PostId { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime TimeStamp { get; set; }

    // Identifies the author who wrote this post.
    // Nullable, so a post can be detached from the author when the user uses "Forget me!".
    // Null means the post is shown as "deleted user".
    public int? AuthorId { get; set; }
    // Reference to the author who wrote this post. Null if the author has been forgotten.
    public Author? Author { get; set; }

    // Soft delete (Lock, section 12.4.4): instead of deleting the row, we mark it as deleted.
    // A filter in BisonDBContext makes sure deleted posts are never loaded.
    public bool IsDeleted { get; set; }
}

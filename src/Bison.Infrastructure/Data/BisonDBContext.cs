using Bison.Core.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace Bison.Infrastructure.Data
{

    public class BisonDBContext : IdentityDbContext<IdentityUser>
    {
        public BisonDBContext(DbContextOptions<BisonDBContext> options) : base(options)
        {
        }

        public DbSet<Post> Posts => Set<Post>();
        public DbSet<Observation> Observations => Set<Observation>();
        public DbSet<Comment> Comments => Set<Comment>();
        public DbSet<Proposal> Proposals => Set<Proposal>();
        public DbSet<Author> Authors => Set<Author>();
        public DbSet<Taxon> Taxons => Set<Taxon>();

        //Gives access to loading, adding and removing likes via EF Core.
        public DbSet<ObservationLike> ObservationLikes => Set<ObservationLike>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);


            //Table-per-Hierachy - this is used so we won't need three seperate tables for Observations, comments and proposals
            //Instead we create one table in which we will have a "PostType" which show what kind of posts we are dealing with
            modelBuilder.Entity<Post>()
                .HasDiscriminator<string>("PostType")
                .HasValue<Observation>("observation")
                .HasValue<Comment>("Comment")
                .HasValue<Proposal>("Proposal");


            //Author-Posts relationsship:
            //
            modelBuilder.Entity<Post>()
                .HasOne(p => p.Author) //Each post has one related thing accessed by the Author, aka one-to-one
                .WithMany(a => a.Posts) //Each Author has a related thing to a collection of posts, aka one-to-many
                .HasForeignKey(p => p.AuthorId) //Using author as a navigation property
                .IsRequired(false) // A post can exist without an author ("deleted user").
                .OnDelete(DeleteBehavior.SetNull); // If an Author is deleted, the posts are detached instead of being deleted.

            // Global query filter (Lock 12.4.4): soft-deleted posts are never loaded,
            // unless you explicitly write .IgnoreQueryFilters().
            modelBuilder.Entity<Post>()
                .HasQueryFilter(p => !p.IsDeleted);


            //Taxon to Taxon relationship

            modelBuilder.Entity<Taxon>()
                .HasOne(t => t.Parent) //One-To-One
                .WithMany(t => t.Children) //One-to-Many
                .HasForeignKey(t => t.ParentId)
                .OnDelete(DeleteBehavior.Restrict); //Avoids cascading deletions

            // Observations to Taxons
            modelBuilder.Entity<Observation>()
                .HasOne(o => o.Taxon)
                .WithMany() //Empty withMany() since there is no way for a taxon to reveal anything about an observation
                .HasForeignKey(p => p.TaxonId);

            //proposals -> Observations aka the relationship proposed about
            modelBuilder.Entity<Proposal>()
                .HasOne(p => p.Observation)
                .WithMany(o => o.Proposals)
                .HasForeignKey(p => p.ObservationId)
                .OnDelete(DeleteBehavior.Restrict);
            //Restrict on delete behavior here is essential, since the deletion of a proposal, could delete the observation
            // AND also delete the comments (See ER below.) Therefore we change the begavior to restrict this cascade deletion

            //comment -> observations
            modelBuilder.Entity<Comment>()
                .HasOne(c => c.Observation)
                .WithMany(o => o.Comments)
                .HasForeignKey(c => c.ObservationId)
                .OnDelete(DeleteBehavior.Restrict);

           var likes = modelBuilder.Entity<ObservationLike>();

            //one user can only like the same observations once.
           likes.HasKey(like=> new{like.ObservationId, like.UserId});

           //observationId points to the observation:
           likes.HasOne(like=>like.Observation)
           .WithMany(o=> o.likes)
           .HasForeignKey(like => like.ObservationId);

           // Matches the query filter on Post: likes on a soft-deleted observation should not be loaded either.
           // Without this, EF Core warns, because a like could otherwise point to an "invisible" observation.
           likes.HasQueryFilter(like => !like.Observation.IsDeleted);


          //UserId is deliberately not a foreign key: likes are kept when a user
          // is forgotten, as an anonymous ID that no longer points to any account.
            likes.HasIndex(like => like.UserId);

        }

    }
}

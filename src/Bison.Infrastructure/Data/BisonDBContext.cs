using Bison.Core.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Bison.Infrastructure.Data
{

    public class BisonDBContext : IdentityDbContext<ApplicationUser>
    {
        public BisonDBContext(DbContextOptions<BisonDBContext> options) : base(options)
        {
        }

        public DbSet<Post> Posts { get; set; } = null;
        public DbSet<Observation> Observations { get; set; } = null;
        public DbSet<Comment> Comments { get; set; } = null;
        public DbSet<Proposal> Proposals { get; set; } = null;
        public DbSet<Author> Authors { get; set; } = null;
        public DbSet<Taxon> Taxons { get; set; } = null;

        //Giver adgang til at hente, tilføje og fjerne likes via EF Core.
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
                .IsRequired(false) // En post kan eksistere uden forfatter ("deleted user").
                .OnDelete(DeleteBehavior.SetNull); // Slettes en Author, kobles posts fra i stedet for at blive slettet.

            // Author -> ApplicationUser: hver login-bruger har højst én forfatter.
            // Author ligger i Bison.Core, som ikke kender ApplicationUser, så relationen sættes op her uden navigation.
            modelBuilder.Entity<Author>()
                .HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.SetNull); // Slettes login-brugeren, mister forfatteren bare koblingen.

            // Unikt indeks: to forfattere kan ikke pege på samme bruger. Flere NULL-værdier er tilladt.
            modelBuilder.Entity<Author>()
                .HasIndex(a => a.UserId)
                .IsUnique();

            // Global query filter (Lock 12.4.4): soft-deletede posts bliver aldrig hentet,
            // medmindre man eksplicit skriver .IgnoreQueryFilters().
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

           // Matcher query filteret på Post: likes på en soft-deletet observation skal heller ikke hentes.
           // Uden dette advarer EF Core, fordi en like ellers kunne pege på en "usynlig" observation.
           likes.HasQueryFilter(like => !like.Observation.IsDeleted);


          //userId points to one user:
            likes.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(like => like.UserId);

        }

    }
}

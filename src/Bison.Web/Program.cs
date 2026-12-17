using Bison.Infrastructure.Data;
using Bison.Infrastructure.Repositories;
using Bison.Infrastructure.Services;
using Bison.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages(o =>
{
    o.Conventions.AddPageRoute("/Public", "/");
}); // added razor pages to the program

var envPath  = Environment.GetEnvironmentVariable("BISONDBPATH");   // may be null
var tempPath = Path.Combine(Path.GetTempPath(), "bison.db");        // fallback
var dbPath   = envPath ?? tempPath;

builder.Services.AddDbContext<BisonDBContext>(options => options.UseSqlite($"Data Source={dbPath}"));
builder.Services.AddScoped<IPostRepository, PostRepository>();
builder.Services.AddScoped<IUserActivityService, UserActivityService>();

builder.Services.AddScoped<IFilterService, FilterService>();


//when a page asks for a IPictureStorage, it gets a LocalPictureStorage in wwwroot/uploads
builder.Services.AddScoped<IObservationService, ObservationService>();
builder.Services.AddScoped<IPictureStorage, LocalPictureStorage>();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
options.SignIn.RequireConfirmedAccount = false;

options.User.RequireUniqueEmail = true;
options.Password.RequiredLength = 6;

options.Password.RequiredUniqueChars = 1;
options.Password.RequireNonAlphanumeric = false;
options.Password.RequireLowercase = false;
options.Password.RequireUppercase = false;
options.Password.RequireDigit = false;
})
.AddEntityFrameworkStores<BisonDBContext>();

var gitHubClientId = builder.Configuration["authentication:github:clientId"];
var gitHubClientSecret = builder.Configuration["authentication:github:clientSecret"];

// GitHub login requires keys that only exist in user secrets or on Azure. Without this condition
// pages with login give 500 errors where the keys are missing, e.g. in GitHub Actions.
if (!string.IsNullOrEmpty(gitHubClientId) && !string.IsNullOrEmpty(gitHubClientSecret))
{
    builder.Services.AddAuthentication()
        .AddGitHub(o =>
        {
            o.ClientId = gitHubClientId;
            o.ClientSecret = gitHubClientSecret;
            o.CallbackPath = "/signin-github";
        });
}

var app = builder.Build(); //building the webapplication itself (metadata)

using (var scope = app.Services.CreateScope())
{
    var context  = scope.ServiceProvider.GetRequiredService<BisonDBContext>();
    context.Database.Migrate(); //only creates the database if it doesn't exist at all
    DbInitializer.SeedDatabase(context);

    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    await DbInitializer.SeedUsersAsync(userManager);
}

app.UseStaticFiles(); // connects the browser to the files in wwwroot -> i.e. css styling etc. so it isn't just text
app.UseAuthentication();// who the person is, i.e. login, and what they have access to.
app.UseAuthorization(); //what the logged-in person is allowed to do, i.e. which pages they have access to.

app.MapRazorPages(); // connects URL to razor pages

app.Run();

// Makes the (otherwise implicitly generated) Program class public and accessible, so
// WebApplicationFactory<Program> can be used from Bison.Tests to run the service in-memory.
namespace Bison.Web
{
    public partial class Program { }
}

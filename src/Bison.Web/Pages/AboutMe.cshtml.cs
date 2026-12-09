using System.Security.Claims;
using Bison.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Bison.Core.ModelsDTO;
using System.IO.Compression;   // ZipArchive, ZipArchiveMode
using System.Text.Json;        // JsonSerializer
using Microsoft.AspNetCore.Mvc; // IActionResult

namespace Bison.Web.Pages;

// Kræver login, for at man kan se siden.
[Authorize]
public class AboutMeModel : PageModel
{
    private readonly IUserActivityService _activity;

    public List<ObservationDto> Observations { get; set; } = new();

    public List<CommentDto> Comments { get; set; } = new();

    public List<ProposalDto> Proposals { get; set; } = new();

    public string Name {get; set;} = "";

    public string Email {get; set;} = "";

    public AboutMeModel(IUserActivityService activity)
    {
        _activity = activity;
    }

    //shows the page
    public IActionResult OnGet()
    {
        if (!LoadData()) return Forbid();
        return Page();
    }

    //creates the zip file
    //OnGetDownload is a razer page method that allows the user to download something when pressing (onGet)
    public IActionResult OnGetDownload()
    {
        if (!LoadData()) return Forbid();

        //memory-stream: a file that only lives within memory
        //using this we avoid putting temporary files on disc
        using var ms = new MemoryStream();

        //ziparchive works as an onject and can put files into a zip
        //.Create means we make a new zip
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            AddJson(zip, "profile.json", new { Name, Email });
            AddJson(zip, "observations.json", Observations);
            AddJson(zip, "comments.json", Comments);
            AddJson(zip, "proposals.json", Proposals);
        }
        //here we start the download and names it my-data.zip
        //to array give all bytes to the zip so we don't lose data
        return File(ms.ToArray(), "application/zip", "my-data.zip");
    }

    public bool LoadData()
    {
        Name = User.Identity?.Name ?? "";
        Email = User.FindFirstValue(ClaimTypes.Email) ?? "";

        if (string.IsNullOrEmpty(Email))
            return false;

        Observations = _activity.GetObservationsByEmail(Email);
        Comments = _activity.GetCommentsByEmail(Email);
        Proposals = _activity.GetProposalsByEmail(Email);

        return true;
    }

    //structures the file pretty and makes it readablee
    private static void AddJson<T>(ZipArchive zip, string name, T data)
    {
        var entry = zip.CreateEntry(name);
        using var stream = entry.Open();
        JsonSerializer.Serialize(stream, data, new JsonSerializerOptions { WriteIndented = true });
    }
}

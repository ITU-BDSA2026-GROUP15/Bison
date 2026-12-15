using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Bison.Infrastructure.Services;

//saves the picture in wwwroot/uploads folder
public class LocalPictureStorage : IPictureStorage
{
    private const long MaxSize = 5 * 1024 * 1024; //this is the size of 5 mb
    private static readonly Dictionary<string, string> AllowedTypes = new()
    {
    ["image/jpeg"] = ".jpg",
    ["image/png"]  = ".png",
    ["image/webp"] = ".webp",
    ["image/heic"] = ".heic",
    };

    //gives us the path to wwwroot/uploads later, can differ if started on azure as i understand it
    private readonly IWebHostEnvironment _env;

    public LocalPictureStorage(IWebHostEnvironment env)
    {
        _env = env;
    }

    //checks if the form is valid, both in file size and type, true if allowed
    public bool IsValid(IFormFile file)
    {
        return file.Length > 0
               && file.Length <= MaxSize
               && AllowedTypes.ContainsKey(file.ContentType);
    }

    //saves and return as url for instance /uploads/abc.jpg
    public async Task<string> SaveAsync(IFormFile file)
    {
        //makes the path to wwwroot/uploads, and creates the folder, if it does not exist
        var folder = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(folder);

        //makes a unique name and combines it with the path from above
        var fileName = Guid.NewGuid() + AllowedTypes[file.ContentType];
        var path = Path.Combine(folder, fileName);

        await using var stream = new FileStream(path, FileMode.Create);
        await file.CopyToAsync(stream);

        return "/uploads/" + fileName;
    }
}

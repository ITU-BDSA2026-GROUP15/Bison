using Bison.Infrastructure.Services;
using Microsoft.AspNetCore.Http;

namespace Bison.Razor.Tests;

// testing which files a user can upload
public class LocalPictureStorageTests
{
    private const long MaxSize = 5 * 1024 * 1024; // 5 MB

    private readonly LocalPictureStorage _storage = new(null!);

    // creating arbitrary file to test
    private static IFormFile CreateFile(long size, string contentType)
    {
        return new FormFile(Stream.Null, 0, size, "Picture", "picture")
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }
}

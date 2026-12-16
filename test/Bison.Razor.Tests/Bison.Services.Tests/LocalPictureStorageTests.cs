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

    [Theory]
    [InlineData("image/jpeg")]
    [InlineData("image/png")]
    [InlineData("image/webp")]
    [InlineData("image/heic")]
    // is this file type allowed? should assert true
    public void IsValid_AllowedType_ReturnsTrue(string contentType)
    {
        Assert.True(_storage.IsValid(CreateFile(100, contentType)));
    }

    [Theory]
    [InlineData("text/html")]
    [InlineData("image/svg+xml")]
    [InlineData("application/pdf")]
    // is this file type allowed? should assert false
    public void IsValid_OtherType_ReturnsFalse(string contentType)
    {
        Assert.False(_storage.IsValid(CreateFile(100, contentType)));
    }

    [Fact]
    // should assert false that a empty file is valid
    public void IsValid_EmptyFile_ReturnsFalse()
    {
        Assert.False(_storage.IsValid(CreateFile(0, "image/png")));
    }

    [Fact]
    // tests that it rejects a file exactly one byte over allowed size, but allows a file at exactly max size <3
    public void IsValid_MaxSize_IsTheLimit()
    {
        Assert.True(_storage.IsValid(CreateFile(MaxSize, "image/png")));
        Assert.False(_storage.IsValid(CreateFile(MaxSize + 1, "image/png")));
    }
}

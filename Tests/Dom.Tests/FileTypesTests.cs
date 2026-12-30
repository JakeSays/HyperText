using HyperText.Dom.Addresses;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class FileTypesTests
{
    [Theory]
    [InlineData("a.JPG", "image/jpeg")]
    [InlineData("a.b.webm", "video/webm")]
    [InlineData("a", "")]
    [InlineData("a.", "")]
    [InlineData("a.unknown", "")]
    public void NamesHaveMediaTypes(string name, string type)
    {
        Assert.Equal(type, FileTypes.FindMediaType(name));
    }

    // The name of the file is the last part of the path.
    [Theory]
    [InlineData("https://a.example/b.png?c=d.gif#e.webp", "image/png")]
    [InlineData("https://a.example/b.png/c", "")]
    [InlineData("https://a.example", "")]
    [InlineData("cid:a.gif", "image/gif")]
    [InlineData("data:image/svg+xml;base64,PHN2Zy8+", "image/svg+xml")]
    [InlineData("data:,a.png", "")]
    [InlineData("a/b.png?c.gif", "image/png")]
    public void AddressesHaveMediaTypes(string address, string type)
    {
        Assert.Equal(type, FileTypes.FindAddressType(address));
    }
}

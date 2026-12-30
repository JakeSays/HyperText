using System;
using System.Text;
using HyperText.Dom;
using HyperText.Editing.Images;
using HyperText.Painting.Images;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Editing.Tests.Images;

public sealed class ImageEmbedderTests
{
    // The smallest files of these formats: one pixel each
    private const string Gif = "R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7";
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    [Fact]
    public void PicturesMoveOutOfMarkup()
    {
        var content = Parse($"<img src=\"data:image/png;base64,{Png}\"><p style=\"background: url(data:image/gif;base64,{Gif})\">a</p>");
        var embedder = new ImageEmbedder();
        embedder.Embed(content);
        Assert.Equal(2, embedder.Images.Count);
        var picture = embedder.Images[0];
        Assert.Equal("image/png", picture.MediaType);
        Assert.Equal("image1.png", picture.FileName);
        Assert.Equal(Convert.FromBase64String(Png), picture.Data.ToArray());
        Assert.Equal("image2.gif", embedder.Images[1].FileName);
        Assert.Equal($"<img src=\"cid:{picture.ContentId}\"><p style=\"background: url(&quot;cid:{embedder.Images[1].ContentId}&quot;)\">a</p>", content.InnerHtml);
    }

    [Fact]
    public void SamePictureIsEmbeddedOnce()
    {
        var content = Parse($"<img src=\"data:image/png;base64,{Png}\"><img src=\"data:image/png;base64,{Png}\">");
        var embedder = new ImageEmbedder();
        embedder.Embed(content);
        Assert.Single(embedder.Images);
    }

    // The type in the address can be wrong.
    [Theory]
    [InlineData("data:image/jpeg;base64," + Gif, "image/gif")]
    [InlineData("data:,GIF89a", "image/gif")]
    [InlineData("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg'/%3E", "image/svg+xml")]
    public void ContentDecidesAboutType(string address, string expected)
    {
        var content = Parse($"<img src=\"{address}\">");
        var embedder = new ImageEmbedder();
        embedder.Embed(content);
        Assert.Equal(expected, Assert.Single(embedder.Images).MediaType);
    }

    [Theory]
    [InlineData("https://a.example/b.png")]
    [InlineData("cid:a@b")]
    [InlineData("data:text/html,<p>a")]
    [InlineData("data:image/png;base64,%%%")]
    public void OtherAddressesStay(string address)
    {
        var content = Parse($"<img src=\"{address}\">");
        var embedder = new ImageEmbedder();
        embedder.Embed(content);
        Assert.Empty(embedder.Images);
        Assert.Equal(address, ((Element)content.FirstChild!).GetAttribute(HtmlAttribute.Src));
    }

    // Copying within a message must not add the same file again.
    [Fact]
    public void KnownPictureKeepsItsAddress()
    {
        const string Address = "cid:logo@a.example";
        var images = CreateStore();
        images.Add(Address, Convert.FromBase64String(Png));
        var content = Parse($"<img src=\"{Address}\"><img src=\"https://a.example/b.png\">");
        new ImageUnpacker(images, 1000).Unpack(content);
        Assert.Equal($"<img src=\"data:image/png;base64,{Png}\"><img src=\"https://a.example/b.png\">", content.InnerHtml);

        var embedder = new ImageEmbedder(images);
        embedder.Embed(content);
        Assert.Empty(embedder.Images);
        Assert.Equal($"<img src=\"{Address}\"><img src=\"https://a.example/b.png\">", content.InnerHtml);
    }

    [Fact]
    public void LargePicturesAreLeftOutOfCopy()
    {
        const string Address = "cid:logo@a.example";
        var images = CreateStore();
        images.Add(Address, Convert.FromBase64String(Png));
        var content = Parse($"<img src=\"{Address}\"><img src=\"{Address}\">");
        new ImageUnpacker(images, Png.Length + 50).Unpack(content);
        Assert.Equal($"<img src=\"data:image/png;base64,{Png}\"><img src=\"{Address}\">", content.InnerHtml);
    }

    // The address of a picture from the internet works everywhere.
    [Fact]
    public void RemotePictureIsNotKept()
    {
        const string Address = "https://a.example/b.png";
        var images = CreateStore();
        Assert.NotNull(images.Add(Address, Convert.FromBase64String(Png)));
        Assert.Null(images.FindFile(Address));
        Assert.Null(images.Add("cid:a", Encoding.UTF8.GetBytes("no picture")));
        Assert.Null(images.FindFile("cid:a"));
    }

    private static Element Parse(string markup)
    {
        return new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, TestContext.Current.CancellationToken).Document.Body!;
    }

    private static ImageStore CreateStore()
    {
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument("", TestContext.Current.CancellationToken).Document;
        return new PageRenderer(document, new StyleEnvironment(new MediaEnvironment())).Images;
    }
}

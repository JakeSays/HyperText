using HyperText.Editing.Images;
using Xunit;

namespace HyperText.Editing.Tests.Output;

public sealed class DocumentWriterTests
{
    // Pictures that came with the document keep their address, because their files are somewhere else.
    [Fact]
    public void TextContainsAddedPictures()
    {
        var type = ImageFileType.Find("GIF8"u8)!;
        var used = EmbeddedImage.Create("GIF8"u8.ToArray(), type, 1);
        var unused = EmbeddedImage.Create("GIF87a"u8.ToArray(), type, 2);
        var address = $"cid:{used.ContentId}";
        using var message = new EditedMessage($"<p>a[]</p><img src=\"{address}\"><p style=\"background: url({address})\">b</p><img src=\"cid:c@a.example\">");
        const string Data = "data:image/gif;base64,R0lGOA==";
        const string Expected = $"<body><p>a</p><img src=\"{Data}\"><p style=\"background: url({Data})\">b</p><img src=\"cid:c@a.example\"></body></html>";
        Assert.EndsWith(Expected, message.Editor.CreateHtml([used, unused]));

        // The document itself stays as it is.
        Assert.Contains(address, message.GetMarkup());
    }

    [Fact]
    public void UnconfirmedTextIsLeftOut()
    {
        using var message = new EditedMessage("<p>a[]b</p>");
        message.Editor.SetComposition("xy");
        Assert.EndsWith("<body><p>ab</p></body></html>", message.Editor.CreateHtml([]));
        Assert.Equal("<p>axy[]b</p>", message.GetMarkup());
        Assert.True(message.Editor.HasComposition);
    }
}

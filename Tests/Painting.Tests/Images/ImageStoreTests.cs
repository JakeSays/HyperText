using System;
using System.Linq;
using System.Text;
using HyperText.Layout.Boxes;
using HyperText.Layout.Images;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Images;

// The files of images: which ones the page requests, and what the store does with them
public sealed class ImageStoreTests
{
    private const string Drawing = "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"20\" height=\"10\"><rect width=\"20\" height=\"10\" fill=\"red\"/></svg>";

    // The host gets each URI once, together with the size in the markup.
    [Fact]
    public void PageRequestsEachFileOnce()
    {
        using var page = new DrawnPage("<img src=\"cid:a\" width=30 height=40><img src=\"cid:a\"><img src=\" cid:b#x \"><img src=\"data:image/gif;base64,\"><img src=\"\"><img>");
        var requests = page.Images.DequeueRequests();
        Assert.Equal(["cid:a", "cid:b"], requests.Select(static request => request.ResolvedUri));
        Assert.Equal(["cid:a", "cid:b#x"], requests.Select(static request => request.Uri));
        Assert.Equal(30, requests[0].Width);
        Assert.Equal(40, requests[0].Height);
        Assert.Null(requests[1].Width);

        Assert.Empty(page.Images.DequeueRequests());
    }

    [Fact]
    public void ArrivedFileIsVisible()
    {
        using var page = new DrawnPage("<img src=\"cid:a\" style=\"display: block\">");
        page.AddFile("cid:a", Drawing);
        Assert.Equal("rr-", page.DescribeRow(0, 3));
        Assert.Empty(page.Images.DequeueRequests());
    }

    // The place of an image is empty until its file arrives. If the host cannot deliver it, the
    // description is visible.
    [Fact]
    public void MissingFileCanBeRequestedAgain()
    {
        using var page = new DrawnPage("<img id=a src=\"cid:a\">");
        var image = page.GetElement("a");
        Assert.Null(page.Images.FindContent(image));

        page.Images.AddFailure("cid:a");
        Assert.Same(ReplacedContent.Unavailable, page.Images.FindContent(image));

        page.Images.ForgetFailures();
        page.Images.DequeueRequests();
        Assert.Null(page.Images.FindContent(image));
        Assert.Equal("cid:a", Assert.Single(page.Images.DequeueRequests()).ResolvedUri);
    }

    // The host already loads the image, so another layout does not request it again.
    [Fact]
    public void PageDoesNotRequestPendingFileAgain()
    {
        using var page = new DrawnPage("<img id=a src=\"cid:a\">");
        Assert.Single(page.Images.DequeueRequests());
        page.UpdateFiles();
        Assert.Empty(page.Images.DequeueRequests());

        page.Images.ForgetFailures();
        page.UpdateFiles();
        Assert.Empty(page.Images.DequeueRequests());
    }

    // An image that is not downloaded keeps its placeholder until the host has a result.
    [Fact]
    public void PostponedFileCanBeRequestedAgain()
    {
        using var page = new DrawnPage("<img id=a src=\"cid:a\">");
        var image = page.GetElement("a");
        page.Images.HasPlaceholders = true;
        page.Images.DequeueRequests();
        page.Images.Postpone("cid:a");
        Assert.True(page.Images.FindContent(image)!.IsPostponed);
        Assert.Empty(page.Images.DequeueRequests());

        page.Images.ForgetFailures();
        Assert.True(page.Images.FindContent(image)!.IsPostponed);
        Assert.Equal("cid:a", Assert.Single(page.Images.DequeueRequests()).ResolvedUri);

        page.Images.AddFailure("cid:a");
        Assert.Same(ReplacedContent.Unavailable, page.Images.FindContent(image));
    }

    [Fact]
    public void PostponedFileIsMissingWithoutPlaceholders()
    {
        using var page = new DrawnPage("<img id=a src=\"cid:a\">");
        page.Images.DequeueRequests();
        page.Images.Postpone("cid:a");
        Assert.Same(ReplacedContent.Unavailable, page.Images.FindContent(page.GetElement("a")));
        Assert.Same(ReplacedContent.Unavailable, page.Images.FindImage("cid:a"));
    }

    // On paper, nothing arrives later.
    [Fact]
    public void StoreCanTreatMissingFileAsFailure()
    {
        using var page = new DrawnPage("<img id=a src=\"cid:a\">");
        page.Images.IsBlocking = true;
        Assert.Same(ReplacedContent.Unavailable, page.Images.FindContent(page.GetElement("a")));
    }

    [Fact]
    public void DamagedFileCountsAsMissing()
    {
        using var page = new DrawnPage("<img id=a src=\"cid:a\">");
        Assert.Null(page.Images.Add("cid:a", Encoding.UTF8.GetBytes("nothing")));
        Assert.Same(ReplacedContent.Unavailable, page.Images.FindContent(page.GetElement("a")));
        Assert.Null(page.Images.FindFile("cid:a"));
    }

    // A copy of the content needs the files that are only in this message.
    [Fact]
    public void StoreKeepsFilesOfMessage()
    {
        using var page = new DrawnPage("");
        var file = new GifBuilder(2, 1, null).Add(1, 0).Build();
        Assert.Equal(2, page.Images.Add("cid:a", file)!.Width);
        page.Images.Add("https://a.example/b.gif", new GifBuilder(3, 1, null).Add(1, 0).Build());
        Assert.Equal(file, page.Images.FindFile("cid:a")!.Value.ToArray());
        Assert.Equal(file, page.Images.FindFile("cid:a#x")!.Value.ToArray());
        Assert.Null(page.Images.FindFile("https://a.example/b.gif"));
        Assert.Equal("cid:a", page.Images.FindUri(file));
        Assert.Null(page.Images.FindUri(new GifBuilder(3, 1, null).Add(1, 0).Build()));
        Assert.True(page.Images.EncodePixels("https://a.example/b.gif")!.AsSpan().StartsWith(PngFormat.Signature));
        Assert.Null(page.Images.EncodePixels("cid:x"));
    }

    // Paper uses the files of the screen, but only their first picture.
    [Fact]
    public void OtherStoreCanUseFiles()
    {
        using var screen = new DrawnPage("");
        screen.Images.Add("cid:a", new GifBuilder(2, 1, 0).Add(1, 100).Add(2, 100).Build());
        screen.Images.Add("cid:b", Encoding.UTF8.GetBytes(Drawing));
        screen.Images.AddFailure("cid:c");
        Assert.True(screen.Images.HasAnimations);

        using var paper = new DrawnPage("<img id=a src=\"cid:a\"><img id=b src=\"cid:b\"><img id=c src=\"cid:c\">");
        paper.Images.HasStillImages = true;
        paper.Images.CopyImages(screen.Images);
        Assert.False(paper.Images.HasAnimations);
        Assert.Equal(2, paper.Images.FindContent(paper.GetElement("a"))!.Width);
        Assert.Equal(20, paper.Images.FindContent(paper.GetElement("b"))!.Width);
        Assert.Null(paper.Images.FindContent(paper.GetElement("c")));
        Assert.Equal("cid:c", Assert.Single(paper.Images.DequeueRequests()).ResolvedUri);
    }
}

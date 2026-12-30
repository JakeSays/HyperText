using System.Linq;
using System.Numerics;
using System.Text;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Painting.Pages;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Images;

// The frames for images that the host has not downloaded. The file of each image is 120 pixels wide and 60 pixels high.
public sealed class ImagePlaceholderTests
{
    private const string Address = "https://a.example/b.svg";
    private const string Drawing =
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"120\" height=\"60\"><rect width=\"120\" height=\"60\" fill=\"red\"/></svg>";

    // Nothing moves when the image arrives, if the message contains its size.
    [Theory]
    [InlineData("<img id=a src=\"{0}\" width=120 height=60 alt=\"A long description of the image\">")]
    [InlineData("<img id=a src=\"{0}\" width=80 height=40 style=\"border: 3px solid; padding: 5px; margin: 7px\">")]
    [InlineData("<img id=a src=\"{0}\" width=120 height=60 style=\"max-width: 100%; height: auto\">")]
    [InlineData("<img id=a src=\"{0}\" width=120 height=60 style=\"width: auto; height: auto\">")]
    [InlineData("<img id=a src=\"{0}\" width=120 height=60 style=\"display: block; width: 100%; height: auto\">")]
    [InlineData("<div style=\"width: 50px\"><img id=a src=\"{0}\" width=120 height=60 style=\"max-width: 100%; height: auto\"></div>")]
    [InlineData("<img id=a src=\"{0}\" width=120 height=60 align=left>")]
    [InlineData("<img id=a src=\"{0}\" style=\"width: 90px; height: 30px; vertical-align: middle\">")]
    [InlineData("<img id=a src=\"{0}\" style=\"width: 50%; height: 30px\">")]
    [InlineData("<img id=a src=\"{0}\" style=\"width: 90px; aspect-ratio: 3\">")]
    [InlineData("<table><tr><td><img id=a src=\"{0}\" width=120 height=60 style=\"width: 100%; height: auto\"></td><td>text text text</td></tr></table>")]
    [InlineData("<table width=100%><tr><td>text</td><td><img id=a src=\"{0}\" width=120 height=60></td></tr></table>")]
    [InlineData("<div style=\"display: flex\"><img id=a src=\"{0}\" width=120 height=60><p>text</p></div>")]
    [InlineData("<div style=\"display: grid; grid-template-columns: auto 1fr\"><img id=a src=\"{0}\" width=120 height=60><p>text</p></div>")]
    [InlineData("<a href=\"https://a.example\"><img id=a src=\"{0}\" width=2 height=2 alt=\"text\"></a>")]
    [InlineData("<div style=\"writing-mode: vertical-rl\"><img id=a src=\"{0}\" width=120 height=60 alt=\"text\"></div>")]
    [InlineData("<div style=\"position: relative\"><img id=a src=\"{0}\" width=120 height=60 style=\"position: absolute; right: 10px; bottom: 0\"></div>")]
    public void PlaceholderHasSizeOfImage(string markup)
    {
        using var page = CreatePage("<p id=x>text</p>" + string.Format(null, markup, Address) + " and more <p id=y>text</p>");
        var before = DescribePlaces(page);

        page.AddFile(Address, Drawing);
        Assert.False(page.Images.FindContent(page.GetElement("a"))!.IsPostponed);
        Assert.Equal(before, DescribePlaces(page));
    }

    // The frame and the small picture are gray and transparent. The text is only there if it fits.
    [Theory]
    [InlineData("width=120 height=60", true, false)]
    [InlineData("width=120 height=60 alt=\"\"", true, false)]
    [InlineData("width=120 height=60 alt=\"some words\"", true, true)]
    [InlineData("width=60 height=20 alt=\"somewords\"", false, true)]
    [InlineData("width=30 height=30 alt=\"unreasonable\"", true, false)]
    [InlineData("width=120 height=60 alt=\"some words\" style=\"font-size: 70px\"", true, false)]
    [InlineData("width=120 height=60 alt=\"some words\" style=\"font-size: 0\"", true, false)]
    [InlineData("width=18 height=18 alt=\"unreasonable\"", true, false)]
    [InlineData("width=24 height=24 alt=\"\U0001F642\"", false, true)]
    [InlineData("width=8 height=8 alt=\"\U0001F642\"", false, true)]
    [InlineData("width=100 height=100 alt=\"\U0001F642\"", true, true)]
    [InlineData("width=16 height=16 alt=\"some words\"", false, false)]
    [InlineData("width=600 height=1 alt=\"some words\"", false, false)]
    [InlineData("width=1 height=1", false, false)]
    public void ContentFitsIntoTheFrame(string attributes, bool hasIcon, bool hasText)
    {
        using var page = CreatePage($"<img id=a src=\"{Address}\" {attributes}>");
        var image = Assert.IsType<LayoutReplaced>(page.Page.Text.FindBox(page.GetElement("a")));
        var children = image.LastResult!.Box.Children;
        var content = children.IsEmpty
            ? []
            : children[0].Fragment.Children;
        Assert.Equal(hasIcon, content.Any(static child => child.Fragment.Node is LayoutReplaced));
        Assert.Equal(hasText, content.Any(static child => child.Fragment.Node is LayoutBlock));
        foreach (var child in content)
        {
            Assert.True(child.Offset.Left >= LayoutUnit.Zero && child.Offset.Top >= LayoutUnit.Zero);
            Assert.True(child.Offset.Left + child.Fragment.Size.Width <= image.LastResult.Box.Size.Width);
            Assert.True(child.Offset.Top + child.Fragment.Size.Height <= image.LastResult.Box.Size.Height);
        }
    }

    // A small image is only visible if it has a name. All others are often only distances.
    [Theory]
    [InlineData("width=10 height=10 alt=\"some words\"", true)]
    [InlineData("width=10 height=10 alt=\"\"", false)]
    [InlineData("width=10 height=10", false)]
    [InlineData("width=100 height=4 alt=\"some words\"", false)]
    [InlineData("width=20 height=20", true)]
    public void SmallImageNeedsName(string attributes, bool hasFrame)
    {
        using var page = CreatePage($"<img src=\"{Address}\" {attributes} style=\"display: block\">");
        Assert.Equal(hasFrame, page.FindColor(2, 2) != "#ffffff");
    }

    [Fact]
    public void FrameIsVisibleOnEveryBackground()
    {
        using var page = CreatePage($"<div style=\"background: black\"><img src=\"{Address}\" width=100 height=50></div><img src=\"{Address}\" width=100 height=50>");
        Assert.Equal("#0d0d0d", page.FindColor(10, 10));
        Assert.Equal("#f2f2f2", page.FindColor(10, 60));
    }

    // A long text ends with an ellipsis after the last complete line.
    [Fact]
    public void LongTextEndsBeforeTheFrame()
    {
        using var page = CreatePage($"<img id=a src=\"{Address}\" width=100 height=40 alt=\"one two three four five six seven eight nine ten eleven twelve thirteen fourteen\">");
        var image = (LayoutReplaced)page.Page.Text.FindBox(page.GetElement("a"))!;
        var text = image.LastResult!.Box.Children[0].Fragment.Children.Single(static child => child.Fragment.Node is LayoutBlock);
        Assert.True(text.Fragment.Size.Height <= LayoutUnit.FromPixels(34));
        Assert.True(text.Offset.Left + text.Fragment.Size.Width <= LayoutUnit.FromPixels(97));
    }

    // If the size is unknown, the frame is as large as its content, or the text is a part of the line.
    [Theory]
    [InlineData("width=200 alt=\"some words\"", 200)]
    [InlineData("alt=\"\"", 0)]
    [InlineData("style=\"display: block; width: 100%\"", 400)]
    public void UnknownSizeDependsOnText(string attributes, int width)
    {
        using var page = CreatePage($"<img id=a src=\"{Address}\" {attributes}>");
        var box = Assert.IsType<LayoutBlock>(page.Page.Text.FindBox(page.GetElement("a")));
        Assert.Equal(width, box.LastResult!.Box.Size.Width.ToInteger());
    }

    // The mouse only finds the image itself.
    [Fact]
    public void PlaceholderIsNoTargetOfItsOwn()
    {
        using var page = CreatePage($"<img id=a src=\"{Address}\" width=120 height=60 alt=\"some words\">");
        Assert.IsType<LayoutReplaced>(PageHitTester.Find(page.Page, new Vector2(60, 30)).Node);
    }

    // Other pictures of a page do not have a placeholder.
    [Fact]
    public void OnlyImagesHavePlaceholders()
    {
        using var page = CreatePage($"<object id=a data=\"{Address}\" width=100 height=50><p id=b>text</p></object><div style=\"width: 20px; height: 20px; background: url({Address})\"></div>");
        Assert.NotNull(page.Page.Text.FindBox(page.GetElement("b")));
        Assert.Equal("#ffffff", page.FindColor(10, 40));
    }

    private static DrawnPage CreatePage(string markup)
    {
        var page = new DrawnPage(markup);
        page.Images.HasPlaceholders = true;
        page.Images.DequeueRequests();
        page.Images.Postpone(Address);
        page.UpdateFiles();
        return page;
    }

    // The places of all boxes and texts except for the content of the images
    private static string DescribePlaces(DrawnPage page)
    {
        var output = new StringBuilder();
        AddPlaces(output, page.Page.Root);
        return output.ToString();
    }

    private static void AddPlaces(StringBuilder output, BoxFragment box)
    {
        output.Append(box.Node.Source?.NodeName).Append(' ').Append(box.Size).Append('\n');
        if (box.Node is LayoutReplaced)
        {
            return;
        }

        foreach (var item in box.Lines)
        {
            output.Append(item.Kind).Append(' ').Append(item.Rect).Append('\n');
            if (item.Box is { IsInlineBox: false } content)
            {
                AddPlaces(output, content);
            }
        }

        foreach (var child in box.Children)
        {
            output.Append(child.Offset).Append(' ');
            AddPlaces(output, child.Fragment);
        }
    }
}

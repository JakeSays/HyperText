using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Images;

// Pictures in the elements "object" and "embed", and the poster of a video
public sealed class EmbeddedFileTests
{
    // A drawing with a size of 40 x 10 pixels
    private const string File = "data:image/svg+xml,%3Csvg xmlns=%22http://www.w3.org/2000/svg%22 width=%2240%22 height=%2210%22%3E"
        + "%3Crect width=%2240%22 height=%2210%22 fill=%22blue%22/%3E%3C/svg%3E";

    // The usual size for a file of an unknown size is 300 x 150 pixels. The size is missing if the
    // element displays the content of its tag.
    [Theory]
    [InlineData("<object id=x data='{0}'>text</object>", "40 x 10")]
    [InlineData("<object id=x data='{0}' type='IMAGE/SVG+XML; charset=utf-8'>text</object>", "40 x 10")]
    [InlineData("<object id=x data='{0}' type=text/html>text</object>", null)]
    [InlineData("<object id=x data='{0}' classid=y>text</object>", null)]
    [InlineData("<object id=x data='data:image/png,wrong'>text</object>", null)]
    [InlineData("<object id=x data='data:image/png,wrong'></object>", null)]
    [InlineData("<object id=x data=y.html>text</object>", null)]
    [InlineData("<object id=x data=y.html> <param name=y value=z> </object>", "300 x 150")]
    [InlineData("<object id=x width=50 height=20></object>", "50 x 20")]
    [InlineData("<object id=x data=y.png>text</object>", "0 x 0")]
    [InlineData("<embed id=x src='{0}'>", "40 x 10")]
    [InlineData("<embed id=x src='{0}' width=80>", "80 x 20")]
    [InlineData("<embed id=x src=y.html>", "300 x 150")]
    [InlineData("<embed id=x type=image/png src='data:image/png,wrong' width=9 height=8>", "9 x 8")]
    [InlineData("<video id=x poster='{0}'>text</video>", "40 x 10")]
    [InlineData("<video id=x poster='data:image/png,wrong'>text</video>", null)]
    [InlineData("<video id=x>text</video>", null)]
    public void PictureDefinesSize(string markup, string? expected)
    {
        using var page = new DrawnPage(markup.Replace("{0}", File));
        Assert.Equal(expected, FindSize(page));
    }

    [Fact]
    public void ElementWithoutFileIsMissing()
    {
        using var page = new DrawnPage("<embed id=x width=80>");
        Assert.Null(page.Page.Text.FindBox(page.GetElement("x")));
    }

    [Theory]
    [InlineData("object", HtmlAttribute.Data)]
    [InlineData("embed", HtmlAttribute.Src)]
    [InlineData("video", HtmlAttribute.Poster)]
    public void PictureIsVisible(string tag, HtmlAttribute attribute)
    {
        using var page = new DrawnPage($"<{tag} id=x style='display: block' {attribute}='{File}'></{tag}>");
        Assert.Equal("bbbb--", page.DescribeRow(0, 6));
    }

    // The element is a window for an SVG file, but it scales all other pictures.
    [Theory]
    [InlineData("object", HtmlAttribute.Data, "bbbb----")]
    [InlineData("embed", HtmlAttribute.Src, "bbbb----")]
    [InlineData("video", HtmlAttribute.Poster, "bbbbbbbb")]
    public void DrawingKeepsSizeInWindow(string tag, HtmlAttribute attribute, string expected)
    {
        using var page = new DrawnPage($"<{tag} style='display: block; width: 80px; height: 10px; object-fit: fill' {attribute}='{File}'></{tag}>");
        Assert.Equal(expected, page.DescribeRow(0, 8));
    }

    // The view box of the file fits into the window, whatever the size of the drawing is.
    [Theory]
    [InlineData("width=%2240%22 height=%2210%22")]
    [InlineData("width=%2240%22 height=%220%22")]
    [InlineData("width=%2250%25%22 height=%2250%25%22")]
    public void ViewBoxFillsWindow(string size)
    {
        var file = $"data:image/svg+xml,%3Csvg xmlns=%22http://www.w3.org/2000/svg%22 viewBox=%220 0 4 1%22 {size}%3E"
            + "%3Crect width=%224%22 height=%221%22 fill=%22blue%22/%3E%3C/svg%3E";
        using var page = new DrawnPage($"<object style='display: block; width: 80px; height: 20px' data='{file}'></object>");
        Assert.Equal("bbbbbbbb--", page.DescribeRow(0, 10));
        Assert.Equal("bbbbbbbb--", page.DescribeRow(1, 10));
    }

    // The box covers 11 whole pixels, although its height is only 10.5.
    [Fact]
    public void DrawingFillsAllPixelsOfItsBox()
    {
        const string Drawing = "data:image/svg+xml,%3Csvg xmlns=%22http://www.w3.org/2000/svg%22 viewBox=%220 0 80 21%22%3E"
            + "%3Crect width=%2280%22 height=%2221%22 fill=%22blue%22/%3E%3C/svg%3E";
        using var page = new DrawnPage($"<img style='display: block; width: 40px; height: 10.5px; background: red' src='{Drawing}'>");
        Assert.Equal("#0000ff", page.FindColor(0, 5));
        Assert.Equal("#0000ff", page.FindColor(39, 5));
        Assert.Equal("#0000ff", page.FindColor(20, 0));
        Assert.Equal("#0000ff", page.FindColor(20, 10));
        Assert.Equal("#ffffff", page.FindColor(20, 11));
    }

    // The same element can display a picture and the content of its tag one after the other.
    [Fact]
    public void ChangedUriReplacesContent()
    {
        using var page = new DrawnPage("a<object id=x data=y.html><i>text</i></object>b");
        Assert.Null(FindSize(page));
        var element = page.GetElement("x");
        element.SetAttribute(HtmlAttribute.Data, File);
        page.Draw();
        Assert.Equal("40 x 10", FindSize(page));
        element.SetAttribute(HtmlAttribute.Classid, "y");
        page.Draw();
        Assert.Null(FindSize(page));
        Assert.IsType<LayoutInline>(page.Page.Text.FindBox(element));
        element.RemoveAttribute(HtmlAttribute.Data);
        element.FirstChild!.Remove();
        page.Draw();
        Assert.Equal("300 x 150", FindSize(page));
    }

    private static string? FindSize(DrawnPage page)
    {
        return page.Page.Text.FindBox(page.GetElement("x")) is LayoutReplaced { LastResult.Box.Size: var size }
            ? $"{size.Width.ToSingle()} x {size.Height.ToSingle()}"
            : null;
    }
}

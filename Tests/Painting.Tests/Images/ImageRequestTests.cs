using System.Linq;
using HyperText.Layout.Geometry;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Painting.Tests.Images;

public sealed class ImageRequestTests
{
    // Only one image of the function is necessary: the first one with a known format, or the one
    // for the screen.
    [Theory]
    [InlineData("image-set('a' type('image/jxl'), 'b' type('image/png'), 'c')", "b")]
    [InlineData("image-set('a' 2x type('image/jxl'), 'b' 2x, 'c' 1x type('image/jxl'))", "b")]
    [InlineData("image-set('a' 2x, 'b' 1x)", "b")]
    [InlineData("image-set('a' type('image/jxl'))", null)]
    public void FunctionChoosesImage(string value, string? expected)
    {
        var markup = $"<div style=\"width: 10px; height: 10px; background: {value}\"></div>";
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, TestContext.Current.CancellationToken).Document;
        using var renderer = new PageRenderer(document, new StyleEnvironment(new MediaEnvironment(), fonts: PageRenderer.CreateMeasurer()));
        var size = new PhysicalSize(LayoutUnit.FromPixels(100), LayoutUnit.FromPixels(100));
        renderer.Render(size, size, TestContext.Current.CancellationToken);
        Assert.Equal(expected, renderer.Images.DequeueRequests().Select(static request => request.ResolvedUri).SingleOrDefault());
    }
}

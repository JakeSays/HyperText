using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Effects;

// Styles that refer to elements of another SVG file
public sealed class OtherFileTests
{
    private const string Address = "https://example.com/shapes.svg";

    private const string File = """
        <svg xmlns="http://www.w3.org/2000/svg">
            <style>.stop { stop-color: #0f0 } #copy { fill: #0f0 }</style>
            <clipPath id="clip"><rect width="20" height="10" /></clipPath>
            <clipPath id="letters"><text y="10" font-size="10">x</text></clipPath>
            <mask id="mask"><rect x="10" width="10" height="10" fill="#fff" /></mask>
            <filter id="green" color-interpolation-filters="sRGB"><feFlood flood-color="#0f0" /></filter>
            <linearGradient id="gradient"><stop class="stop" /></linearGradient>
            <pattern id="pattern" width="1" height="1"><rect width="50" height="50" fill="url(#gradient)" /></pattern>
            <marker id="marker" markerUnits="userSpaceOnUse" markerWidth="10" markerHeight="10"><rect width="10" height="10" fill="#0f0" /></marker>
            <rect id="copy" width="20" height="10" />
            <rect id="hidden" display="none" width="20" height="10" />
        </svg>
        """;

    [Theory]
    [InlineData("clip-path: url({0}#clip)", "rr--")]
    [InlineData("mask-image: url({0}#mask)", "-r--")]
    [InlineData("filter: url({0}#green)", "gggg")]
    [InlineData("clip-path: url({0}#missing)", "rrrr")]
    [InlineData("filter: url({0}#missing)", "rrrr")]
    [InlineData("filter: url({0})", "rrrr")]
    public void EffectOfBoxIsInOtherFile(string style, string expected)
    {
        const string Markup = "<div style='background: #f00; width: 40px; height: 10px; {0}'></div>";
        using var page = CreatePage(Markup.Replace("{0}", style.Replace("{0}", Address)));

        Assert.Equal(expected, page.DescribeRow(0, 4));
    }

    [Theory]
    [InlineData("<rect width=40 height=10 fill='url({0}#gradient)' />", "gggg")]
    [InlineData("<rect width=40 height=10 fill='url({0}#pattern)' />", "gggg")]
    [InlineData("<rect width=40 height=10 fill='url({0}#missing) #00f' />", "bbbb")]
    [InlineData("<path d='M0 5H40' stroke=#f00 stroke-width=10 marker-end='url({0}#marker)' marker-start='url({0}#marker)' />", "grrr")]
    [InlineData("<rect width=40 height=10 fill=#f00 clip-path='url({0}#clip)' />", "rr--")]
    [InlineData("<rect width=40 height=10 fill=#f00 mask='url({0}#mask)' />", "-r--")]
    [InlineData("<use href='{0}#copy' x=10 />", "-gg-")]
    [InlineData("<use href='{0}#hidden' x=10 />", "----")]
    [InlineData("<use href='{0}#missing' x=10 />", "----")]
    public void ShapeUsesOtherFile(string shape, string expected)
    {
        using var page = CreatePage($"<svg width=100 height=20 style='display: block'>{shape.Replace("{0}", Address)}</svg>");

        Assert.Equal(expected, page.DescribeRow(0, 4));
    }

    // The upper left corner of the symbol is at the end of the line.
    [Fact]
    public void MarkerIsInOtherFile()
    {
        using var page = CreatePage($"<svg width=100 height=20 style='display: block'><path d='M0 0H10' marker-end='url({Address}#marker)' /></svg>");

        Assert.Equal("-g-", page.DescribeRow(0, 3));
    }

    // A shape in the other file can have text, whose layout depends on the fonts of the file.
    [Fact]
    public void TextInOtherFileClips()
    {
        using var page = CreatePage($"<div style='background: #f00; width: 40px; height: 10px; clip-path: url({Address}#letters)'></div>");

        Assert.Equal("---", page.DescribeRow(0, 4)[1..]);
        Assert.NotEqual("#ffffff", page.FindColor(2, 7));
    }

    [Fact]
    public void FileCanBePartOfMessage()
    {
        const string Data = "data:image/svg+xml,"
            + "%3Csvg xmlns='http://www.w3.org/2000/svg'%3E%3CclipPath id='clip'%3E%3Crect width='20' height='10' /%3E%3C/clipPath%3E%3C/svg%3E";
        using var page = new DrawnPage($"<div style=\"background: #f00; width: 40px; height: 10px; clip-path: url(&quot;{Data}#clip&quot;)\"></div>");

        Assert.Equal("rr--", page.DescribeRow(0, 4));
        Assert.Empty(page.Images.DequeueRequests());
    }

    // The host receives one request for a file, which does not contain the name of the element.
    [Fact]
    public void HostDeliversFile()
    {
        using var page = new DrawnPage($"""
            <div style='background: #f00; width: 40px; height: 10px; clip-path: url({Address}#clip); mask-image: url({Address}#mask)'></div>
            """);

        var request = Assert.Single(page.Images.DequeueRequests());
        Assert.Equal(Address, request.Address);
        page.AddFile(Address, File);
        Assert.Equal("-r--", page.DescribeRow(0, 4));
        Assert.Empty(page.Images.DequeueRequests());
    }

    // An address with the name of an element can also stand for the whole file, as for any other image.
    [Fact]
    public void MaskCanBeWholeFile()
    {
        const string Image = "<svg xmlns='http://www.w3.org/2000/svg' width='40' height='10'><rect id='a' width='20' height='10' /></svg>";
        using var page = new DrawnPage($"<div style='background: #f00; width: 40px; height: 10px; mask-image: url({Address}#a)'></div>");
        page.AddFile(Address, Image);

        Assert.Equal("rr--", page.DescribeRow(0, 4));
    }

    // The host delivers the files one after the other, because only the first one contains the address of the next.
    [Theory]
    [InlineData("nested.svg#shape", "-gg-")]
    [InlineData("nested.svg#picture", "gg--")]
    [InlineData("nested.svg#circle", "----")]
    [InlineData("whole.svg", "ggg-")]
    [InlineData("whole.svg#target", "ggg-")]
    public void CopyLoadsFurtherFiles(string address, string expected)
    {
        const string Nested = """
            <svg xmlns="http://www.w3.org/2000/svg">
                <g id="shape"><use href="shapes.svg#copy" x="10" /></g>
                <g id="picture"><image href="picture.svg" width="20" height="10" /></g>
                <g id="circle"><use href="nested.svg#circle" /></g>
            </svg>
            """;
        const string Picture = "<svg xmlns='http://www.w3.org/2000/svg' width='20' height='10'><rect width='20' height='10' fill='#0f0' /></svg>";
        const string Whole = "<svg xmlns='http://www.w3.org/2000/svg'><style>:target { fill: #0f0 }</style><rect id='target' width='30' height='10' /></svg>";
        const int MaximumFileCount = 5;
        using var page = new DrawnPage($"<svg width=100 height=20 style='display: block'><use href='https://example.com/{address}' fill=#0f0 /></svg>");
        for (var i = 0; i < MaximumFileCount; i++)
        {
            foreach (var request in page.Images.DequeueRequests())
            {
                var file = request.Address[(request.Address.LastIndexOf('/') + 1)..] switch
                {
                    "nested.svg" => Nested,
                    "picture.svg" => Picture,
                    "whole.svg" => Whole,
                    "shapes.svg" => File,
                    _ => null,
                };
                Assert.NotNull(file);
                page.AddFile(request.Address, file);
            }
        }

        Assert.Equal(expected, page.DescribeRow(0, 4));
    }

    // A file whose elements only have an effect cannot load anything.
    [Fact]
    public void ClipPathDoesNotLoadFiles()
    {
        const string Markup = "<svg xmlns='http://www.w3.org/2000/svg'><clipPath id='a'><use href='shapes.svg#copy' /></clipPath></svg>";
        const string OtherAddress = "https://example.com/other.svg";
        using var page = new DrawnPage($"<div style='background: #f00; width: 40px; height: 10px; clip-path: url({OtherAddress}#a)'></div>");
        page.Images.DequeueRequests();
        page.AddFile(OtherAddress, Markup);

        Assert.Equal("----", page.DescribeRow(0, 4));
        Assert.Empty(page.Images.DequeueRequests());
    }

    // As in Chrome, a mask that does not exist hides a box, but not a shape.
    [Theory]
    [InlineData("<div style='background: #f00; width: 20px; height: 10px; {0}'></div>", "mask-image: url(#missing)", "--")]
    [InlineData("<div style='background: #f00; width: 20px; height: 10px; {0}'></div>", "mask-image: url(invalid://missing)", "--")]
    [InlineData("<svg width=20 height=10 style='display: block'><rect width=20 height=10 fill=#f00 style='{0}' /></svg>", "mask-image: url(#missing)", "rr")]
    [InlineData("<svg width=20 height=10 style='display: block'><rect width=20 height=10 fill=#f00 style='{0}' /></svg>", "mask-image: url(invalid://missing)", "rr")]
    [InlineData("<svg width=20 height=10 style='display: block'><rect width=20 height=10 fill=#f00 style='{0}' /></svg>", "mask-image: image-set(url(invalid://missing))", "rr")]
    [InlineData("<svg width=20 height=10 style='display: block'><rect width=20 height=10 fill=#f00 style='{0}' /></svg>", "mask-image: url(invalid://missing), url(invalid://missing)", "--")]
    [InlineData("<svg width=20 height=10 style='display: block'><rect width=20 height=10 fill=#f00 style='{0}' /></svg>", "mask-image: linear-gradient(transparent, transparent)", "--")]
    public void MissingMaskOnlyHidesBoxes(string markup, string style, string expected)
    {
        using var page = new DrawnPage(markup.Replace("{0}", style));
        page.Images.AddFailure("invalid://missing");
        page.Draw();

        Assert.Equal(expected, page.DescribeRow(0, 2));
    }

    private static DrawnPage CreatePage(string markup)
    {
        var page = new DrawnPage(markup);
        page.AddFile(Address, File);
        return page;
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Parsing;
using HyperText.Style.Environment;
using HyperText.Style.Images;
using HyperText.Style.Selectors;
using Xunit;

namespace HyperText.Style.Tests.Images;

public sealed class ImageSourceSelectorTests
{
    // Browsers display the first file with a format that they can decode.
    [Theory]
    [InlineData("image/avif", true, "a")]
    [InlineData("image/avif", false, "b")]
    [InlineData(" IMAGE/AVIF; codecs=av01 ", true, "a")]
    [InlineData(" IMAGE/AVIF; codecs=av01 ", false, "b")]
    [InlineData("image/webp", false, "a")]
    [InlineData("", false, "a")]
    [InlineData("image/jxl", true, "b")]
    [InlineData("a", true, "b")]
    public void FormatDecides(string type, bool supportsAvif, string expected)
    {
        var markup = $"<picture><source type='{type}' srcset='a'><source type='image/png' srcset='b'><img src='c'></picture>";
        Assert.Equal(expected, FindAddress(markup, supportsAvif));
    }

    [Fact]
    public void ImageWithoutSuitableSourceStays()
    {
        Assert.Equal("c", FindAddress("<picture><source type='image/avif' srcset='a'><img src='c'></picture>", false));

        // If the type is missing, the source could have any format.
        Assert.Equal("a", FindAddress("<picture><source srcset='a'><img src='c'></picture>", false));
    }

    // Only an image that is loaded later can choose its file by the width in the layout.
    [Theory]
    [InlineData("<img loading=lazy sizes=auto srcset='a 100w, b 300w'>", true, "a", "b")]
    [InlineData("<img loading=LAZY sizes='AUTO, 20px' srcset='a 100w, b 300w'>", true, "a", "b")]
    [InlineData("<img loading=lazy sizes='auto 20px' srcset='a 100w, b 300w'>", false, "b", "b")]
    [InlineData("<img sizes='auto, 20px' srcset='a 100w, b 300w'>", false, "a", "a")]
    [InlineData("<img loading=lazy srcset='a 100w, b 300w'>", false, "b", "b")]
    [InlineData("<img loading=lazy sizes=auto srcset='a 1x, b 2x'>", false, "a", "a")]
    [InlineData("<img loading=lazy sizes=auto src=a>", false, "a", "a")]
    [InlineData("<picture><source srcset='a 100w, b 300w'><img loading=lazy sizes=auto></picture>", true, "a", "b")]
    [InlineData("<picture><source sizes=20px srcset='a 100w, b 300w'><img loading=lazy sizes=auto></picture>", false, "a", "a")]
    public void WidthInLayoutDecides(string markup, bool needsWidth, string addressForSmallImage, string addressForLargeImage)
    {
        const float SmallWidth = 50;
        const float LargeWidth = 200;
        var image = Parse(markup).QuerySelector("img")!;
        var selector = CreateSelector(false);

        Assert.Equal(needsWidth, selector.NeedsLayoutWidth(image));
        Assert.Equal(addressForSmallImage, selector.FindSource(image, SmallWidth)?.Address);
        Assert.Equal(addressForLargeImage, selector.FindSource(image, LargeWidth)?.Address);
    }

    // Each line contains an image and the address that Chrome chooses.
    [Fact]
    public void ChoiceIsThatOfChrome()
    {
        var differences = new List<string>();
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "TestData", "ImageSources.txt")))
        {
            var fields = line.Split('\t');
            var address = FindAddress(fields[0], true) ?? "";
            if (address != fields[1])
            {
                differences.Add($"{fields[0]} | {fields[1]} | {address}");
            }
        }

        Assert.Empty(differences);
    }

    private static string? FindAddress(string markup, bool supportsAvif)
    {
        return CreateSelector(supportsAvif).FindSource(Parse(markup).QuerySelector("img")!)?.Address;
    }

    private static Document Parse(string markup)
    {
        return new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, TestContext.Current.CancellationToken).Document;
    }

    private static ImageSourceSelector CreateSelector(bool supportsAvif)
    {
        var context = new CssParserContext(true, false, new CssParserOptions());
        return new ImageSourceSelector(new StyleEnvironment(), context, new ImageFormats(() => supportsAvif));
    }
}

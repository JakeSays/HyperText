using System;
using System.Linq;
using HyperText.Fonts;
using HyperText.Fonts.Tests;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

public sealed class WebFontTests
{
    private const string MarkA = "@font-face { font-family: web; src: url(mark-a.ttf) }";
    private const string MarkB = "@font-face { font-family: other; src: url(mark-b.ttf) }";

    // The request for a font that nobody needs would only show the sender that somebody reads the
    // message.
    [Theory]
    [InlineData("<p style='font-family: web'>A</p>", "mark-a.ttf")]
    [InlineData("<p style='font-family: WEB, other'>A</p>", "mark-a.ttf")]
    [InlineData("<p style='font-family: other'>A</p><p style='font-family: web'>A</p>", "mark-b.ttf mark-a.ttf")]
    [InlineData("<p>A</p>", "")]
    [InlineData("<p style='font-family: web; display: none'>A</p>", "")]
    public void PageRequestsUsedFonts(string markup, string expected)
    {
        using var page = new WebFontPage($"<style>{MarkA}{MarkB}</style>{markup}");
        Assert.Equal(expected, page.FindRequests());
        Assert.Equal("", page.FindRequests());
    }

    [Fact]
    public void NextFontReplacesMissingFile()
    {
        using var page = new WebFontPage($"<style>{MarkA}</style><p style='font-family: web, Arial'>A</p>");
        var oldFamily = page.FindFamilies();
        Assert.NotEqual("MarkA", oldFamily);
        page.Add("mark-a.ttf");
        Assert.Equal("MarkA", page.FindFamilies());
        Assert.Equal(1.5f, page.FindLetterWidth(), 0.01f);

        // Another font of the same style does not have to load again.
        page.Renderer.Fonts.ForgetFailures();
        Assert.Equal("MarkA", page.FindFamilies());
    }

    [Theory]
    [InlineData("url(lost.ttf), url(mark-a.ttf)", "lost.ttf")]
    // A damaged file counts like a missing one.
    [InlineData("url(damaged.ttf), url(mark-a.ttf)", "damaged.ttf")]
    // Browsers skip formats that they do not support.
    [InlineData("url(old.eot), url(lost.ttf) format('truetype'), url(mark-a.ttf)", "lost.ttf")]
    [InlineData("url(old.svg) format('svg'), url(lost.ttf), url(mark-a.ttf)", "lost.ttf")]
    [InlineData("local('No Font With This Name'), url(lost.ttf), url(mark-a.ttf)", "lost.ttf")]
    public void NextSourceReplacesMissingFile(string sources, string firstRequest)
    {
        using var page = new WebFontPage($"<style>@font-face {{ font-family: web; src: {sources} }}</style><p style='font-family: web'>A</p>");
        Assert.Equal(firstRequest, page.FindRequests());
        if (firstRequest == "damaged.ttf")
        {
            page.Add("damaged.ttf", [1, 2, 3]);
        }
        else
        {
            page.Renderer.Fonts.AddFailure("https://example.com/lost.ttf");
        }

        Assert.Equal("mark-a.ttf", page.FindRequests());
        page.Add("mark-a.ttf");
        Assert.Equal("MarkA", page.FindFamilies());
    }

    // If the host lacks a provider, it never delivers anything.
    [Fact]
    public void BlockedFontsAreNotRequested()
    {
        using var page = new WebFontPage($"<style>{MarkA}</style><p style='font-family: web'>A</p>");
        page.Renderer.Fonts.IsBlocking = true;
        Assert.Equal("", page.FindRequests());
        page.Renderer.Fonts.IsBlocking = false;
        page.Renderer.Fonts.ForgetFailures();
        Assert.Equal("mark-a.ttf", page.FindRequests());
    }

    [Fact]
    public void FontCanBeInTheStyleSheet()
    {
        var content = Convert.ToBase64String(TestFonts.Load(TestFonts.Water));
        using var page = new WebFontPage($"<style>@font-face {{ font-family: web; src: url(data:font/woff2;base64,{content}) }}</style><p style='font-family: web'>\u6C34</p>");
        Assert.Equal("", page.FindRequests());
        Assert.Equal("IcTestFullWidth", page.FindFamilies());
    }

    // Each element needs the font for its style, and the URI of a file can have millions of
    // characters. One more copy of it for each element would need at least 400 MB here.
    [Fact]
    public void FontInTheStyleSheetIsReadOnce()
    {
        const int ElementCount = 200;
        const int PaddingLength = 1_000_000;
        const long MaximumMemory = 100_000_000;
        var padding = new string('a', PaddingLength);
        var content = Convert.ToBase64String(TestFonts.Load(TestFonts.Water));
        var elements = string.Concat(Enumerable.Range(1, ElementCount).Select(static size => $"<p style='font: {size}px web'>\u6C34</p>"));
        using var page = new WebFontPage($"<style>@font-face {{ font-family: web; src: url('data:font/woff2;a={padding};base64,{content}') }}</style>{elements}");
        var start = GC.GetAllocatedBytesForCurrentThread();
        page.Render();
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - start, 0, MaximumMemory);
        Assert.Contains("IcTestFullWidth", page.FindFamilies(), StringComparison.Ordinal);
    }

    // The ranges of characters decide which of the fonts are necessary.
    [Theory]
    [InlineData("A", "mark-a.ttf", "MarkA")]
    [InlineData("B", "mark-b.ttf", "MarkB")]
    [InlineData("AB", "mark-a.ttf mark-b.ttf", "MarkA MarkB")]
    [InlineData("BABA", "mark-a.ttf mark-b.ttf", "MarkB MarkA MarkB MarkA")]
    public void RangeLimitsCharacters(string text, string requests, string families)
    {
        const string Rules = "@font-face { font-family: web; src: url(mark-b.ttf); unicode-range: U+42 } @font-face { font-family: web; src: url(mark-a.ttf); unicode-range: U+41 }";
        using var page = new WebFontPage($"<style>{Rules}</style><p style='font-family: web'>{text}</p>");
        Assert.Equal(requests, page.FindRequests());
        foreach (var name in requests.Split(' '))
        {
            page.Add(name);
        }

        Assert.Equal(families, page.FindFamilies());
    }

    // The file has the letter, but it is only for others.
    [Fact]
    public void RangeHidesLetters()
    {
        using var page = new WebFontPage("<style>@font-face { font-family: web; src: url(mark-a.ttf); unicode-range: U+42-5A }</style><p style='font-family: web'>A</p>");
        page.AddAll();
        Assert.NotEqual("MarkA", page.FindFamilies());
    }

    [Theory]
    [InlineData("", "", "mark-b.ttf")]
    // Rules outside layers are the strongest.
    [InlineData("@layer one {", "}", "mark-a.ttf")]
    public void LastRuleWins(string start, string end, string expected)
    {
        var rules = $"{MarkA} {start} @font-face {{ font-family: web; src: url(mark-b.ttf) }} {end}";
        using var page = new WebFontPage($"<style>{rules}</style><p style='font-family: web'>A</p>");
        Assert.Equal(expected, page.FindRequests());
    }

    [Theory]
    [InlineData("", "font-weight: 700", 700)]
    [InlineData("font-weight: 100 500", "font-weight: 700", 500)]
    [InlineData("font-weight: 100 900", "font-weight: 333", 333)]
    [InlineData("", "font-variation-settings: 'wght' 850", 850)]
    [InlineData("font-variation-settings: 'wght' 650", "", 650)]
    [InlineData("font-variation-settings: 'wght' 650", "font-variation-settings: 'wght' 200", 200)]
    public void VariableFontHasAllWeights(string descriptors, string style, int weight)
    {
        using var page = CreateVariablePage(descriptors, $"font-optical-sizing: none; {style}");
        using var expected = CreateVariablePage("", $"font-optical-sizing: none; font-variation-settings: 'wght' {weight}");
        using var normal = CreateVariablePage("", "font-optical-sizing: none");
        Assert.Equal(expected.FindLetterWidth(), page.FindLetterWidth());
        Assert.NotEqual(normal.FindLetterWidth(), page.FindLetterWidth());
    }

    // The painter only makes letters bold if the font does not have such letters according to the
    // rule.
    [Theory]
    [InlineData("", false)]
    [InlineData("font-weight: 100 900", false)]
    [InlineData("font-weight: 100 500", true)]
    public void VariableFontCanLackBoldLetters(string descriptors, bool expected)
    {
        using var page = CreateVariablePage(descriptors, "font-weight: 700");
        Assert.Equal(expected, page.FindBlocks()[0].Font.SkiaFont.Embolden);
    }

    [Theory]
    [InlineData("", "font-stretch: 75%", "'wdth' 75")]
    [InlineData("font-stretch: 90% 110%", "font-stretch: 125%", "'wdth' 110")]
    [InlineData("", "font-optical-sizing: auto", "'opsz' 20")]
    public void VariableFontHasOtherAxes(string descriptors, string style, string settings)
    {
        using var page = CreateVariablePage(descriptors, $"font-optical-sizing: none; {style}");
        using var expected = CreateVariablePage("", $"font-optical-sizing: none; font-variation-settings: {settings}");
        Assert.Equal(expected.FindLetterWidth(), page.FindLetterWidth());
    }

    // Every combination of axes is a font in the memory.
    [Fact]
    public void NumberOfVariantsIsLimited()
    {
        const string Markup = "<style>@font-face { font-family: web; src: url(axes.ttf) } p { font: 20px web; font-optical-sizing: none }</style>"
            + "<p style='font-weight: 100'>e</p><p style='font-weight: 900'>e</p>";
        using var page = new WebFontPage(Markup, new RenderingLimits(maximumFontVariantCount: 1));
        page.AddAll();
        var blocks = page.FindBlocks();
        using var normal = CreateVariablePage("", "font-optical-sizing: none");
        var normalBlock = normal.FindBlocks()[0];
        Assert.NotSame(blocks[0].Font.Face, blocks[1].Font.Face);
        Assert.Equal(normalBlock.Font.GetAdvance(normalBlock.Glyphs[0]), blocks[1].Font.GetAdvance(blocks[1].Glyphs[0]));
    }

    [Theory]
    [InlineData("", "font-weight: 700", true, false)]
    [InlineData("font-weight: 400", "font-weight: 600", true, false)]
    [InlineData("font-weight: 400", "font-weight: 500", false, false)]
    [InlineData("font-weight: 700", "font-weight: 700", false, false)]
    [InlineData("", "font-weight: 700; font-synthesis: style", false, false)]
    [InlineData("", "font-style: italic", false, true)]
    [InlineData("font-style: italic", "font-style: italic", false, false)]
    [InlineData("", "font-style: oblique 10deg", false, false)]
    [InlineData("", "font-style: italic; font-synthesis: weight", false, false)]
    public void PainterCreatesMissingStyles(string descriptors, string style, bool isBold, bool isSlanted)
    {
        using var page = new WebFontPage($"<style>@font-face {{ font-family: web; src: url(mark-a.ttf); {descriptors} }}</style><p style='font-family: web; {style}'>A</p>");
        page.AddAll();
        var font = page.FindBlocks()[0].Font.SkiaFont;
        Assert.Equal(isBold, font.Embolden);
        Assert.Equal(isSlanted, font.SkewX != 0);
    }

    // The file contains a gap of 10 %.
    [Theory]
    [InlineData("", 22)]
    [InlineData("ascent-override: 200%; descent-override: 50%", 52)]
    [InlineData("line-gap-override: 100%", 40)]
    [InlineData("size-adjust: 150%", 33)]
    // The values are relative to the size after its change.
    [InlineData("size-adjust: 200%; ascent-override: 100%; descent-override: 0%", 44)]
    public void DescriptorsChangeLineHeight(string descriptors, float expected)
    {
        using var page = new WebFontPage($"<style>@font-face {{ font-family: web; src: url(mark-a.ttf); {descriptors} }}</style><div style='font-family: web'>A</div>");
        page.AddAll();
        Assert.Equal(expected, page.Render().Size.Height.ToSingle());
    }

    // The height of "x" in this font is 80 % of the size.
    [Theory]
    [InlineData("", "font-size-adjust: 0.4", 10)]
    [InlineData("size-adjust: 300%", "font-size-adjust: 0.4", 10)]
    [InlineData("", "font-size-adjust: none", 20)]
    [InlineData("", "font-size-adjust: from-font", 20)]
    [InlineData("size-adjust: 50%", "", 10)]
    public void LettersHaveAdjustedSize(string descriptors, string style, float expected)
    {
        using var page = new WebFontPage($"<style>@font-face {{ font-family: web; src: url(colors.ttf); {descriptors} }}</style><p style='font-family: web; {style}'>A</p>");
        page.AddAll();
        Assert.Equal(expected, page.FindBlocks()[0].Font.Size, 0.3f);
    }

    // Chrome uses two digits after the decimal point and ignores the others.
    [Theory]
    [InlineData("18.72px", 18.71f)]
    [InlineData("18.75px", 18.75f)]
    [InlineData("10.999px", 10.99f)]
    public void SizeHasTwoDigits(string size, float expected)
    {
        using var page = new WebFontPage($"<p style='font-size: {size}'>A</p>");
        Assert.Equal(expected, page.FindBlocks()[0].Font.Size);
    }

    // The word "local" stands for a single installed font instead of a family.
    [Fact]
    public void InstalledFontHasCompleteName()
    {
        using var installed = SKTypeface.FromFamilyName("Arial", SKFontStyle.Bold);
        var name = FontFile.FindFullNames(installed)[0];
        using var page = new WebFontPage($"<style>@font-face {{ font-family: web; src: local('{name}'), url(lost.ttf) }}</style><p style='font-family: web'>A</p>");
        Assert.Equal("", page.FindRequests());
        var typeface = page.FindBlocks()[0].Font.Face.Typeface;
        Assert.Equal(installed.FamilyName, typeface.FamilyName);
        Assert.Equal(installed.FontWeight, typeface.FontWeight);
    }

    // Units such as "ch" depend on the font as well, so they change when the file arrives.
    [Fact]
    public void UnitsUseTheFont()
    {
        using var page = new WebFontPage("<style>@font-face { font-family: web; src: url(colors.ttf) }</style><div style='font-family: web; height: 10ex'></div>");
        page.AddAll();
        Assert.Equal(160, page.Render().Size.Height.ToSingle());
    }

    // The page finds out itself that the rules for fonts have changed.
    [Fact]
    public void NewRuleChangesFont()
    {
        using var page = new WebFontPage("<p style='font-family: web'>A</p>");
        Assert.DoesNotContain("MarkA", page.FindFamilies(), StringComparison.Ordinal);
        page.Renderer.Styles.ChangeUserSheet("@font-face { font-family: web; src: url(https://example.com/mark-a.ttf) }");
        page.AddAll();
        Assert.Equal("MarkA", page.FindFamilies());
        page.Renderer.Styles.ChangeUserSheet("");
        Assert.DoesNotContain("MarkA", page.FindFamilies(), StringComparison.Ordinal);
    }

    [Fact]
    public void LargeFontCountsAsMissing()
    {
        using var page = new WebFontPage($"<style>{MarkA}</style><p style='font-family: web'>A</p>", new RenderingLimits(maximumFontSize: 1000));
        page.AddAll();
        Assert.DoesNotContain("MarkA", page.FindFamilies(), StringComparison.Ordinal);
    }

    // A selector for the simple form skips fonts with colorful pictures, and the other way around.
    [Theory]
    [InlineData("\u2139\uFE0E")]
    [InlineData("\u2139")]
    public void SelectorChoosesFormOfEmoji(string text)
    {
        using var page = new WebFontPage($"<style>@font-face {{ font-family: web; src: url(simple-emoji.ttf) }}</style><p style='font-family: web'>{text}</p>");
        page.AddAll();
        Assert.Equal("Noto Emoji", page.FindFamilies());
    }

    // The width of a tab is a multiple of a space, but the first font only has a single ideograph.
    [Fact]
    public void TabUsesFontWithSpace()
    {
        using var page = CreateTabPage("web, Arial");
        using var usualPage = CreateTabPage("Arial, web");
        Assert.Equal(usualPage.FindTexts()[^1].Rect.Offset.Left, page.FindTexts()[^1].Rect.Offset.Left);
    }

    // An accent has the same case as the letter before it, so the font is the same as well.
    [Theory]
    [InlineData("a\u0301b", 1)]
    [InlineData("A\u0301b", 2)]
    public void AccentsBelongToSmallCapitals(string text, int expected)
    {
        // Unlike most fonts of Windows, this one does not have small capitals of its own.
        using var page = new WebFontPage($"<p style='font-family: Courier New; font-variant: small-caps'>{text}</p>");
        Assert.Equal(expected, page.FindBlocks().Count);
    }

    private static WebFontPage CreateTabPage(string families)
    {
        const string Rule = "@font-face { font-family: web; src: url(water.woff2) }";
        var page = new WebFontPage($"<style>{Rule}</style><pre style='margin: 0; font: 20px/1 {families}'>&#9;<i style='font-family: web'>\u6C34</i></pre>");
        page.AddAll();
        return page;
    }

    private static WebFontPage CreateVariablePage(string descriptors, string style)
    {
        var page = new WebFontPage($"<style>@font-face {{ font-family: web; src: url(axes.ttf); {descriptors} }} p {{ font-family: web; {style} }}</style><p>e</p>");
        page.AddAll();
        return page;
    }
}

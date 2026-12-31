using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Layout;
using HyperText.Layout.Placements;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Fonts.Tests;

// The fonts of an application for the layout engine
public sealed class FontCollectionTests
{
    // The names of the families are inside of the files.
    [Theory]
    [InlineData(TestFonts.MarkA, "MarkA")]
    [InlineData(TestFonts.MarkB, "MarkB")]
    [InlineData(TestFonts.Pass, "WOFF Test TTF")]
    public void FileHasFamily(string name, string expected)
    {
        var fonts = new FontCollection(false);
        Assert.Equal([expected], fonts.AddFile(TestFonts.Load(name)));
    }

    [Fact]
    public void DamagedFileHasNoFamily()
    {
        var fonts = new FontCollection(false);
        Assert.Empty(fonts.AddFile("no font"u8.ToArray()));
        Assert.Empty(fonts.AddFile(TestFonts.Load(TestFonts.MarkA).AsMemory(0, 100)));
        Assert.Empty(fonts.AddFile(default));
    }

    // Each character has the font that contains it, although the style sheet only contains one of
    // them.
    [Fact]
    public async Task CharactersFindTheirFonts()
    {
        var fonts = new FontCollection(false);
        var first = fonts.AddFile(TestFonts.Load(TestFonts.MarkA)).Single();
        var second = fonts.AddFile(TestFonts.Load(TestFonts.MarkB)).Single();
        Assert.Equal([first, second], await FindFamilies(fonts, $"<p style='font-family: \"{first}\"'>AB</p>"));
        Assert.Equal([second], await FindFamilies(fonts, $"<p style='font-family: \"{second}\"'>B</p>"));
        Assert.Equal([first, second], await FindFamilies(fonts, "<p style='font-family: Missing'>AB</p>"));
    }

    [Fact]
    public async Task ApplicationChoosesGenericFamilies()
    {
        var fonts = new FontCollection(false);
        fonts.AddFile(TestFonts.Load(TestFonts.MarkA));
        var family = fonts.AddFile(TestFonts.Load(TestFonts.Axes)).Single();
        fonts.MonospaceFamily = family;
        Assert.Equal([family], await FindFamilies(fonts, "<p style='font-family: monospace'>ext</p>"));
    }

    // The engine that exists already keeps its fonts.
    [Fact]
    public async Task LaterFilesOnlyMatterForNewEngines()
    {
        var fonts = new FontCollection(false);
        var first = fonts.AddFile(TestFonts.Load(TestFonts.MarkA)).Single();
        using var engine = new LayoutEngine(Parse("<p>AB</p>"), fonts);
        var second = fonts.AddFile(TestFonts.Load(TestFonts.MarkB)).Single();
        Assert.DoesNotContain(second, FindFamilies(await Layout(engine)));
        Assert.Equal([first, second], await FindFamilies(fonts, "<p>AB</p>"));
    }

    // If the installed fonts do not count, the result is the same everywhere.
    [Fact]
    public async Task InstalledFontsAreOptional()
    {
        const string Markup = "<p style='font-family: Arial'>A</p>";
        var fonts = new FontCollection(false);
        var family = fonts.AddFile(TestFonts.Load(TestFonts.MarkA)).Single();
        Assert.Equal([family], await FindFamilies(fonts, Markup));
        var installedFonts = new FontCollection();
        installedFonts.AddFile(TestFonts.Load(TestFonts.MarkA));
        Assert.DoesNotContain(family, await FindFamilies(installedFonts, Markup));
    }

    // Text also has a place if all fonts are missing.
    [Fact]
    public async Task CollectionCanBeEmpty()
    {
        using var engine = new LayoutEngine(Parse("<p>text</p>"), new FontCollection(false));
        Assert.NotNull(await Layout(engine));
    }

    [Fact]
    public async Task FileOfGlyphsIsAvailable()
    {
        var fonts = new FontCollection(false);
        fonts.AddFile(TestFonts.Load(TestFonts.Pass));
        using var engine = new LayoutEngine(Parse("<p style='font-weight: bold; font-style: italic'>PF</p>"), fonts);
        var group = (await Layout(engine)).DrawingOrder.Single(static item => item.Text is not null).Text!.Glyphs.Single();
        Assert.True(group.Font.IsBoldSynthetic);
        Assert.True(group.Font.IsItalicSynthetic);
        Assert.Equal(0, group.Font.FaceIndex);

        // The file is not compressed anymore, so every graphics library can read it.
        var file = new FontCollection(false);
        Assert.Equal([group.Font.FamilyName], file.AddFile(group.Font.ReadFile()));
        Assert.Equal([0, 1, 0, 0], group.Font.ReadFile().Take(4).Select(static value => (int)value));
    }

    private static Document Parse(string markup)
    {
        return new HtmlParser(new HtmlParserOptions()).ParseDocument("<!DOCTYPE html>" + markup, TestContext.Current.CancellationToken).Document;
    }

    private static Task<PageLayout> Layout(LayoutEngine engine)
    {
        return engine.Layout(new RectangleF(0, 0, 400, 300), TestContext.Current.CancellationToken);
    }

    private static async Task<string[]> FindFamilies(FontCollection fonts, string markup)
    {
        using var engine = new LayoutEngine(Parse(markup), fonts);
        return FindFamilies(await Layout(engine));
    }

    private static string[] FindFamilies(PageLayout page)
    {
        return [.. page.DrawingOrder.Where(static item => item.Text is not null).SelectMany(static item => item.Text!.Glyphs).Select(static group => group.Font.FamilyName).Distinct()];
    }
}

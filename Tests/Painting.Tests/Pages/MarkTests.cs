using System.Linq;
using System.Numerics;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Painting.Display;
using HyperText.Painting.Pages;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Pages;

// The marks on top of a page. Each letter has a width of 12 pixels, and each line a height of 30
// pixels.
public sealed class MarkTests
{
    private const string StyleSheet = "<style>p { font: 20px/30px Courier New; margin: 0 }</style>";
    private const string White = "#ffffff";
    private const string Red = "#ff0000";
    private const string Green = "#00ff00";
    private const string Blue = "#0000ff";
    private const string Black = "#000000";

    private static readonly MarkColors Colors = new(CreateColor(1, 0, 0), CreateColor(0, 1, 0), CreateColor(0, 0, 1), CreateColor(0, 0, 0));

    // The marked areas: left, top, right and bottom
    [Theory]
    [InlineData("<p id=a>abc</p>", 1, 2, "12 0 24 30")]
    // The line break is visible as a space.
    [InlineData("<p id=a>ab<br>cd</p>", 1, 4, "12 0 24 30, 24 0 36 30, 0 30 12 60")]
    [InlineData("<p id=a style=\"width: 30px\">ab cd</p>", 1, 4, "12 0 36 30, 0 30 12 60")]
    [InlineData("<p id=a style=\"width: 30px; overflow: hidden\">ab cd</p>", 1, 4, "12 0 24 30, 0 30 12 60")]
    // A mark is as high as the line, or as the letters if these are higher.
    [InlineData("<p id=a style=\"line-height: 40px\">abc</p>", 1, 2, "12 0 24 40")]
    [InlineData("<p id=a style=\"line-height: 10px\">abc</p>", 1, 2, "12 -7 24 16")]
    [InlineData("<p id=a dir=rtl>abc</p>", 1, 2, "376 0 388 30")]
    [InlineData("<p id=a style=\"writing-mode: vertical-rl\">abc</p>", 1, 2, "0 12 30 24")]
    // Only a part of the text can be selected.
    [InlineData("<p id=a>ab<b style=\"user-select: none\">cd</b>ef</p>", 1, 5, "12 0 24 30, 48 0 60 30")]
    [InlineData("<p id=a>a<b style=\"visibility: hidden\">b</b>c</p>", 0, 3, "0 0 12 30, 24 0 36 30")]
    // Here, a transformation does not have an effect.
    [InlineData("<div style=\"transform: translate(100px)\"><p id=a>abc</p></div>", 1, 2, "12 0 24 30")]
    public void FindsMarkedAreas(string markup, int start, int end, string expected)
    {
        using var page = new DrawnPage(StyleSheet + markup);
        var rects = MarkPainter.FindRects(page.Page, CreateMarks(page, start, end, MarkKind.Selection));
        Assert.Equal(expected, string.Join(", ", rects.Select(static rect => $"{rect.Left} {rect.Top} {rect.Right} {rect.Bottom}")));
    }

    [Theory]
    [InlineData(MarkKind.Selection, Red)]
    [InlineData(MarkKind.Match, Green)]
    [InlineData(MarkKind.CurrentMatch, Blue)]
    internal void KindHasColor(MarkKind kind, string expected)
    {
        using var page = new DrawnPage(StyleSheet + "<p id=a>abc</p>");
        page.DrawMarks(CreateMarks(page, 1, 2, kind), Colors);
        Assert.Equal(White, page.FindColor(5, 1));
        Assert.Equal(expected, page.FindColor(18, 1));
        Assert.Equal(White, page.FindColor(30, 1));
    }

    // Unconfirmed text gets a line, and a misspelled word gets a wave. The text itself stays
    // visible.
    [Fact]
    public void SomeMarksAreLines()
    {
        using var page = new DrawnPage(StyleSheet + "<p id=a>a&nbsp;c</p>");
        page.DrawMarks(CreateMarks(page, 1, 2, MarkKind.Composition), Colors);
        Assert.Equal(White, page.FindColor(18, 10));
        Assert.Equal(White, page.FindColor(18, 28));
        Assert.Equal(Black, page.FindColor(18, 29));

        page.DrawMarks(CreateMarks(page, 1, 2, MarkKind.Misspelling), Colors);
        Assert.Equal(White, page.FindColor(18, 10));
        Assert.Equal(White, page.FindColor(18, 29));
        var hasWave = Enumerable.Range(12, 12).All(x => Enumerable.Range(22, 6).Any(y => page.FindColor(x, y) != White));
        Assert.True(hasWave);
    }

    // The marks follow the transformations and the clips of the page.
    [Fact]
    public void MarkIsAtPlaceOfText()
    {
        using var page = new DrawnPage(StyleSheet + "<div style=\"transform: translate(100px, 50px); overflow: hidden; width: 30px\"><p id=a>abc</p></div>");
        page.DrawMarks(CreateMarks(page, 1, 3, MarkKind.Selection), Colors);
        Assert.Equal(White, page.FindColor(18, 1));
        Assert.Equal(White, page.FindColor(105, 51));
        Assert.Equal(Red, page.FindColor(118, 51));
        Assert.Equal(Red, page.FindColor(128, 51));
        Assert.Equal(White, page.FindColor(132, 51));
    }

    // Later kinds cover earlier ones.
    [Fact]
    public void MarksCoverEachOther()
    {
        using var page = new DrawnPage(StyleSheet + "<p id=a>abcd</p>");
        var marks = new PageMarks();
        var block = FindBlock(page);
        marks.Add(block, new TextRange(1, 4), MarkKind.Selection);
        marks.Add(block, new TextRange(0, 3), MarkKind.Match);
        marks.Add(block, new TextRange(2, 3), MarkKind.CurrentMatch);
        page.DrawMarks(marks, Colors);
        Assert.Equal([Green, Red, Red, Red], new[] { 6, 18, 30, 42 }.Select(x => page.FindColor(x, 1)));
    }

    [Fact]
    public void ImageAndCellAreMarkedAsWhole()
    {
        using var page = new DrawnPage(StyleSheet + "<p id=a>a<img id=b width=30 height=10>c</p><table cellspacing=0><tr><td id=c width=50 height=30></table>");
        var marks = new PageMarks();
        marks.AddBox(FindBox(page, "b"));
        marks.AddBox(FindBox(page, "c"));
        page.DrawMarks(marks, Colors);
        Assert.Equal(White, page.FindColor(5, 1));

        // The mark of an image is as high as the line.
        Assert.Equal(Red, page.FindColor(20, 1));
        Assert.Equal(Red, page.FindColor(20, 28));
        Assert.Equal(White, page.FindColor(60, 1));
        Assert.Equal(Red, page.FindColor(25, 45));
    }

    [Fact]
    public void CaretIsInItsBox()
    {
        using var page = new DrawnPage(StyleSheet + "<div style=\"padding: 40px\"><p id=a>a</p></div>");
        var marks = new PageMarks();
        var offset = new PhysicalOffset(LayoutUnit.FromPixels(24), LayoutUnit.Zero);
        marks.SetCaret(FindBlock(page), new PhysicalRect(offset, new PhysicalSize(LayoutUnit.FromPixels(2), LayoutUnit.FromPixels(20))));
        page.DrawMarks(marks, Colors);
        Assert.Equal([White, Black, Black, White], new[] { 63, 64, 65, 66 }.Select(x => page.FindColor(x, 50)));
    }

    [Fact]
    public void PageWithoutMarksNeedsNoPicture()
    {
        using var page = new DrawnPage(StyleSheet + "<p id=a>a</p>");
        Assert.Null(MarkPainter.Paint(page.Page, new PageMarks(), Colors));
    }

    private static PaintColor CreateColor(float red, float green, float blue)
    {
        return new PaintColor(new Vector3(red, green, blue), 1);
    }

    // Marks some characters of the block "a".
    private static PageMarks CreateMarks(DrawnPage page, int start, int end, MarkKind kind)
    {
        var marks = new PageMarks();
        marks.Add(FindBlock(page), new TextRange(start, end), kind);
        return marks;
    }

    private static LayoutBlock FindBlock(DrawnPage page)
    {
        return (LayoutBlock)FindBox(page, "a");
    }

    private static LayoutBox FindBox(DrawnPage page, string id)
    {
        return (LayoutBox)page.Page.Text.FindBox(page.GetElement(id))!;
    }
}

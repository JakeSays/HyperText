using System;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using HyperText.Layout.Placements;
using Xunit;

namespace HyperText.Layout.Tests.Engine;

// The places of boxes, lines, texts and glyphs in the result of the engine
public sealed class PlacementTests
{
    private static TextPlacement FindText(PageLayout page, string text)
    {
        return page.DrawingOrder.Select(static item => item.Text).First(placement => placement?.Text == text)!;
    }

    private static string DescribePoint(Vector3 point)
    {
        return EnginePage.Describe(new RectangleF(point.X, point.Y, 0, 0)).Split(' ')[0];
    }

    [Fact]
    public async Task BoxHasAllAreas()
    {
        using var page = new EnginePage(
            "<div id=a style='margin: 1px; border: solid; border-width: 2px 3px 4px 5px; padding: 6px 7px 8px 9px; height: 10px; border-radius: 20px / 10px'></div>");
        var box = page.FindBox(await page.Layout(100), "a");
        Assert.Equal("1,1 98x30", EnginePage.Describe(box.Bounds));
        Assert.Equal("1,1 98x30", EnginePage.Describe(box.BorderBounds));
        Assert.Equal("1,1 98x30", EnginePage.Describe(box.PositioningBounds));
        Assert.Equal("15,9 74x10", EnginePage.Describe(box.ContentBounds));
        Assert.Equal([2f, 3f, 4f, 5f], [box.Borders.Top, box.Borders.Right, box.Borders.Bottom, box.Borders.Left]);
        Assert.Equal([6f, 7f, 8f, 9f], [box.Padding.Top, box.Padding.Right, box.Padding.Bottom, box.Padding.Left]);
        Assert.Equal(new SizeF(20, 10), box.CornerRadii.TopLeft);
        Assert.Equal(PlacementSides.All, box.Sides);
        Assert.Null(box.Transform);
        Assert.Null(box.BorderOutline);
        Assert.Null(box.Control);
        Assert.True(box.IsVisible);
        Assert.Same(page.GetElement("a"), box.Element);
        Assert.Null(box.Part);
    }

    // The boxes have the order of the document, and the lines contain texts and further boxes.
    [Fact]
    public async Task RootLeadsToEverything()
    {
        using var page = new EnginePage("<div id=a>xx<b id=b style='padding: 0 5px'>yy<i id=c>z</i></b></div><div id=d><p id=e style='margin: 0'></p></div>");
        var layout = await page.Layout();
        var body = layout.Root.Boxes.Single().Boxes.Single();
        Assert.Equal("body", body.Element!.Name.LocalName);
        Assert.Equal(["a", "d"], body.Boxes.Select(static box => box.Element!.Id));
        Assert.Equal("e", body.Boxes[1].Boxes.Single().Element!.Id);
        var line = body.Boxes[0].Lines.Single();
        Assert.Equal("0,0 60x10", EnginePage.Describe(line.Bounds));
        Assert.Equal(8, line.Baseline);
        Assert.Equal("xx", ((TextPlacement)line.Content[0]).Text);
        var bold = (BoxPlacement)line.Content[1];
        Assert.Same(page.FindBox(layout, "b"), bold);
        Assert.Equal("20,0 40x10", EnginePage.Describe(bold.Bounds));
        Assert.Equal("yy", ((TextPlacement)bold.Content[0]).Text);
        var italic = (BoxPlacement)bold.Content[1];
        Assert.Equal("z", ((TextPlacement)italic.Content.Single()).Text);
        Assert.Same(page.GetElement("c"), italic.Content.Single().Element);
    }

    [Fact]
    public async Task ElementInTextHasBoxForEachLine()
    {
        using var page = new EnginePage("<div>xx <b id=a style='border: 1px solid; border-radius: 3px'>yy zz</b></div>");
        var layout = await page.Layout(55);
        var boxes = layout.FindBoxes(page.GetElement("a"));
        Assert.Equal(["30,-1 21x12", "0,9 21x12"], boxes.Select(static box => EnginePage.Describe(box.Bounds)));
        Assert.Equal(PlacementSides.All & ~PlacementSides.Right, boxes[0].Sides);
        Assert.Equal(PlacementSides.All & ~PlacementSides.Left, boxes[1].Sides);
        Assert.Equal([1f, 0f], [boxes[0].Borders.Left, boxes[0].Borders.Right]);
        Assert.Equal([3f, 0f], [boxes[0].CornerRadii.TopLeft.Width, boxes[0].CornerRadii.TopRight.Width]);
        Assert.Equal("0,-1 51x22", page.DescribeBounds(layout, "a"));
    }

    [Fact]
    public async Task ElementsWithoutBoxHaveNoPlace()
    {
        using var page = new EnginePage("<div id=a style='display: none'><b id=b>x</b></div><div id=c style='display: contents'>x</div>");
        var layout = await page.Layout();
        Assert.Null(layout.FindBounds(page.GetElement("a")));
        Assert.Null(layout.FindBounds(page.GetElement("b")));
        Assert.Null(layout.FindBounds(page.GetElement("c")));
        Assert.Empty(layout.FindBoxes(page.GetElement("a")));
        Assert.Empty(layout.FindContent(page.GetElement("a")));
    }

    // The place in the document stays known, although spaces disappear and letters change.
    [Fact]
    public async Task TextRefersToDocument()
    {
        using var page = new EnginePage("<div id=a style='text-transform: uppercase'>  ab \n c&szlig;d</div>");
        var layout = await page.Layout();
        var text = layout.DrawingOrder.Single(static item => item.Text is not null).Text!;
        Assert.Equal("AB CSSD", text.Text);
        Assert.Same(page.GetElement("a").FirstChild, text.Node);
        Assert.Equal(2, text.Start);
        Assert.Equal(10, text.End);
        Assert.False(text.IsRightToLeft);
        var glyphs = text.Glyphs.Single().Glyphs;
        Assert.Equal([0, 1, 2, 3, 4, 5, 6], glyphs.Select(static glyph => glyph.TextIndex));
        Assert.Equal([0f, 10f, 20f, 30f, 40f, 50f, 60f], glyphs.Select(static glyph => MathF.Round(glyph.Position.X)));
        Assert.All(glyphs, static glyph => Assert.Equal(10, glyph.Advance, 0.001f));
        Assert.All(glyphs, static glyph => Assert.Equal(8, glyph.Position.Y));
        Assert.Equal(10, text.Glyphs.Single().Size);
        Assert.Equal(1, text.Glyphs.Single().WidthScale);
    }

    [Fact]
    public async Task GeneratedTextHasNoNode()
    {
        using var page = new EnginePage("<style>#a::before { content: 'yy' }</style><div id=a>x</div><ol style='padding: 0 0 0 50px'><li id=b>z</ol>");
        var layout = await page.Layout();
        var before = FindText(layout, "yy");
        Assert.Null(before.Node);
        Assert.Equal("::before", before.Part);
        Assert.Same(page.GetElement("a"), before.Element);
        var number = FindText(layout, "1. ");
        Assert.Null(number.Node);
        Assert.Equal("::marker", number.Part);
        Assert.Same(page.GetElement("b"), number.Element);
    }

    [Fact]
    public async Task RightToLeftTextStartsOnRightSide()
    {
        using var page = new EnginePage("<div dir=rtl>\u05D0\u05D1 ab</div>");
        var layout = await page.Layout(100);
        var hebrew = layout.DrawingOrder.Select(static item => item.Text!).Single(static text => text.IsRightToLeft);
        Assert.Equal("70,0 30x10", EnginePage.Describe(hebrew.Bounds));

        // The glyphs have the order from left to right, so the last character is the first one.
        Assert.Equal([2, 1, 0], hebrew.Glyphs.SelectMany(static group => group.Glyphs).Select(static glyph => glyph.TextIndex));
        Assert.Equal("50,0 20x10", EnginePage.Describe(FindText(layout, "ab").Bounds));
    }

    // The text is turned to the right, so its baseline is vertical.
    [Fact]
    public async Task VerticalTextHasTransform()
    {
        using var page = new EnginePage("<div style='writing-mode: vertical-rl; height: 50px'>abc</div>");
        var layout = await page.Layout(100);
        var text = FindText(layout, "abc");
        Assert.Equal("0,0 10x30", EnginePage.Describe(text.Bounds));
        var transform = Assert.NotNull(text.LineTransform);
        var glyphs = text.Glyphs.Single().Glyphs;
        var second = Vector2.Transform(new Vector2(glyphs[1].Position.X, glyphs[1].Position.Y), transform);
        Assert.Equal("2,10", DescribePoint(new Vector3(MathF.Round(second.X), MathF.Round(second.Y), 0)));
    }

    [Fact]
    public async Task HiddenThingsStayInTree()
    {
        using var page = new EnginePage("<div id=a style='visibility: hidden; border: 1px solid'>x<b id=b style='visibility: visible'>y</b></div>");
        var layout = await page.Layout();
        var box = page.FindBox(layout, "a");
        Assert.False(box.IsVisible);
        Assert.False(((TextPlacement)box.Lines.Single().Content[0]).IsVisible);
        Assert.True(page.FindBox(layout, "b").IsVisible);
        Assert.Equal("Text b", EnginePage.DescribeOrder(layout));
    }

    // Bounds are the place before the transformation, and the matrix leads to the page.
    [Fact]
    public async Task TransformLeadsToPage()
    {
        using var page = new EnginePage(
            "<div style='transform: translate(10px, 20px)'><div id=a style='width: 20px; height: 10px; transform-origin: 0 0; transform: rotate(90deg) scale(2)'>x</div></div>");
        var layout = await page.Layout(new RectangleF(100, 200, 400, 300), TestContext.Current.CancellationToken);
        Assert.Equal("90,220 20x40", page.DescribeBounds(layout, "a"));
        var box = page.FindBox(layout, "a");
        var transform = Assert.NotNull(box.Transform);
        Assert.Equal("110,220", DescribePoint(Vector3.Transform(new Vector3(box.Bounds.Left, box.Bounds.Top, 0), transform)));
        Assert.Equal("90,260", DescribePoint(Vector3.Transform(new Vector3(box.Bounds.Right, box.Bounds.Bottom, 0), transform)));
        var text = FindText(layout, "x");
        Assert.Equal(transform, text.Transform);

        // Groups contain the same transformations, so an application that draws in the order does
        // not need the matrices of the boxes.
        var matrix = Matrix4x4.Identity;
        foreach (var item in layout.DrawingOrder.TakeWhile(static item => item.Text is null).Where(static item => item.Kind is DrawingItemKind.GroupStart))
        {
            matrix = (item.Group!.ContentTransform ?? Matrix4x4.Identity) * matrix;
        }

        Assert.Equal("110,220", DescribePoint(Vector3.Transform(new Vector3(text.Bounds.Left, text.Bounds.Top, 0), matrix)));
    }

    [Fact]
    public async Task DecorationsBelongToTheirElements()
    {
        using var page = new EnginePage(
            "<div id=a style='text-decoration: underline 2px red; text-decoration-skip-ink: none'>x<b id=b style='text-decoration: line-through wavy blue'>y</b></div>");
        var layout = await page.Layout();
        var underline = FindText(layout, "x").Decorations.Single();
        Assert.Equal(DecorationKind.Underline, underline.Kind);
        Assert.Equal("solid", underline.Style);
        Assert.Equal("rgb(255, 0, 0)", underline.Color);
        Assert.Equal(2, underline.Thickness);
        Assert.False(underline.IsAboveText);
        Assert.Empty(underline.Gaps);
        Assert.Null(underline.Wave);
        Assert.Equal(2, underline.Lines.Single().Height);
        Assert.Equal(10, underline.Lines.Single().Width);

        // The line of the outer element also goes through the inner one.
        var lines = FindText(layout, "y").Decorations;
        Assert.Equal([DecorationKind.Underline, DecorationKind.LineThrough], lines.Select(static line => line.Kind));
        Assert.Equal(["rgb(255, 0, 0)", "rgb(0, 0, 255)"], lines.Select(static line => line.Color));
        Assert.True(lines[1].IsAboveText);
        Assert.NotNull(lines[1].Wave);
        Assert.Empty(lines[1].Lines);
    }

    [Fact]
    public async Task DoubleLineHasTwoRectangles()
    {
        using var page = new EnginePage("<u style='text-decoration-style: double; text-decoration-thickness: 1px'>x</u>");
        var line = FindText(await page.Layout(), "x").Decorations.Single();
        Assert.Equal(2, line.Lines.Length);
        Assert.True(line.Lines[1].Top > line.Lines[0].Top);
    }

    // Letters of this font have a part below the baseline, so the line has a gap there.
    [Fact]
    public async Task LineLeavesGapsAroundLetters()
    {
        using var page = new EnginePage("<u style='font-size: 50px; text-underline-offset: 0; text-decoration-thickness: 1px'>xpx</u>");
        var line = FindText(await page.Layout(), "xpx").Decorations.Single();
        Assert.NotEmpty(line.Gaps);
        Assert.All(line.Gaps, gap => Assert.True(gap.IntersectsWith(line.Bounds)));
    }

    [Fact]
    public async Task EmphasisMarksHaveGlyphs()
    {
        using var page = new EnginePage("<div style='line-height: 30px; text-emphasis: \"x\" red'>ab c</div>");
        var layout = await page.Layout();
        var text = FindText(layout, "ab c");
        var marks = text.EmphasisMarks.Single();
        Assert.Equal(5, marks.Size);

        // Spaces do not have a mark.
        Assert.Equal(3, marks.Glyphs.Length);
        Assert.All(marks.Glyphs, glyph => Assert.True(glyph.Position.Y < text.Baseline - 8));
        Assert.Equal("rgb(255, 0, 0)", page.Engine.GetValue(text, "text-emphasis-color"));
    }

    // The parts of the background of a row are in its cells. A color fills the whole cell, also if
    // it continues in other columns.
    [Fact]
    public async Task PartsOfTablesHaveBackgroundsInCells()
    {
        using var page = new EnginePage(
            "<table style='border-spacing: 2px'><col id=a style='background: red'><col><tr id=b style='background: blue'><td>x<td>x<tr><td colspan=2>x</table>");
        var layout = await page.Layout();
        var items = layout.DrawingOrder
            .Where(static item => item.Kind is DrawingItemKind.Box)
            .Select(static item => $"{item.Box!.Element!.Id} {EnginePage.Describe(item.Bounds)} in {EnginePage.Describe(item.Box.PositioningBounds)}");
        Assert.Equal(["a 2,2 12x12 in 2,2 12x26", "a 2,16 26x12 in 2,2 12x26", "b 2,2 12x12 in 2,2 26x12", "b 16,2 12x12 in 2,2 26x12"], items);

        // The row itself is only in the tree.
        Assert.Equal("2,2 26x12", page.DescribeBounds(layout, "b"));
    }

    [Theory]
    [InlineData("<ul style='margin: 0; padding: 0 0 0 40px'><li id=a>x</ul>", "Symbol a::marker, Text a")]
    [InlineData("<details open><summary id=a>x</summary></details>", "Symbol a::marker, Text a")]
    [InlineData("<table style='border-collapse: collapse'><td id=a style='border: 1px solid'>x</table>", "Rule, Rule, Rule, Rule, Text a")]
    [InlineData("<div id=a style='columns: 2; column-rule: 1px solid; column-fill: auto; height: 10px'>x<br>x</div>", "Rule a, Text a, Text a")]
    [InlineData("<div id=a style='outline: 1px solid'>x</div>", "Text a, Outline a")]
    [InlineData("<div id=a style='box-shadow: 1px 1px red'>x</div>", "Box a, Text a")]
    [InlineData("<div id=a style='border: 0 solid; border-image: linear-gradient(red, blue) 1 / 5px'>x</div>", "Box a, Text a")]
    [InlineData("<body style='background: red'><div id=a>x</div>", "PageBackground, Text a")]
    [InlineData("<input id=a type=checkbox>", "Control a")]
    [InlineData("<textarea id=a style='border: 0; background: none'>x</textarea>", "Text a, Resizer a::-webkit-resizer")]
    [InlineData("<input id=a type=search value=x style='border: 0; background: none'>", "Text a")]
    [InlineData("<input id=a placeholder=x style='border: 0; background: none'>", "Text a::placeholder")]
    [InlineData("<details id=a>x</details>", "Symbol a::marker, Text a")]
    [InlineData("<div id=a style='width: 50px; height: 20px; overflow: scroll'></div>", "ScrollBar a, ScrollBar a, ScrollCorner a::-webkit-scrollbar-corner")]
    [InlineData("<math id=a><mfrac id=b><mi id=c>x</mi><mi id=d>y</mi></mfrac></math>", "Rule b, Text c, Text d")]
    [InlineData("<svg><rect id=a width=5 height=5 /><text id=b y=10>x</text></svg>", "Shape a, Text b")]
    [InlineData("<div id=a></div>", "")]
    public async Task DrawingOrderContainsEverythingVisible(string markup, string expected)
    {
        using var page = new EnginePage(markup);
        Assert.Equal(expected, EnginePage.DescribeOrder(await page.Layout()));
    }

    [Fact]
    public async Task DrawingOrderFollowsStacking()
    {
        using var page = new EnginePage(
            "<style>div { height: 5px; background: red } #b, #c, #e { position: relative }</style>"
            + "<div id=a></div><div id=b style='z-index: 2'></div><div id=c style='z-index: 1'></div><div id=d style='float: left; width: 5px'></div><div id=e style='z-index: -1'></div>"
            + "<div id=f></div>");
        Assert.Equal("Box e, Box a, Box f, Box d, Box c, Box b", EnginePage.DescribeOrder(await page.Layout()));
    }

    [Fact]
    public async Task GroupContainsClipAndEffects()
    {
        using var page = new EnginePage(
            "<div id=a style='opacity: 0.5; clip-path: inset(1px)'><div id=b style='width: 30px; height: 20px; overflow: hidden; border-radius: 4px'>xxxxxxx</div></div>");
        var layout = await page.Layout();
        var groups = layout.DrawingOrder.Where(static item => item.Kind is DrawingItemKind.GroupStart).Select(static item => item.Group!).ToArray();
        Assert.Equal(2, groups.Length);
        Assert.Same(page.GetElement("a"), groups[0].Element);
        Assert.True(groups[0].HasEffects);
        Assert.Equal("0,0 400x20", EnginePage.Describe(groups[0].ReferenceBounds));
        Assert.NotNull(groups[0].ClipPath);
        Assert.Equal("0.5", page.Engine.GetValue(groups[0], "opacity"));
        var clip = groups[1].Clips.Single();
        Assert.False(groups[1].HasEffects);
        Assert.Equal("0,0 30x20", EnginePage.Describe(clip.Bounds));
        Assert.Equal(new SizeF(4, 4), clip.CornerRadii.TopLeft);

        // Each group ends with the same object.
        Assert.Equal([groups[1], groups[0]], layout.DrawingOrder.Where(static item => item.Kind is DrawingItemKind.GroupEnd).Select(static item => item.Group));
    }

    // A filter for what is behind the box is also visible if the box is empty.
    [Fact]
    public async Task EmptyGroupsAreMissing()
    {
        using var page = new EnginePage(
            "<div style='opacity: 0.5'></div><div style='overflow: hidden; height: 5px'></div><div id=a style='backdrop-filter: blur(1px); height: 5px'></div>");
        var layout = await page.Layout();
        Assert.Equal(["GroupStart a", "GroupEnd a"], layout.DrawingOrder.Select(static item => $"{item.Kind} {item.Placement.Element?.Id}"));
        Assert.Equal("0,5 400x5", EnginePage.Describe(layout.DrawingOrder[0].Group!.ReferenceBounds));
    }

    [Fact]
    public async Task ShapesHavePathsAndLines()
    {
        using var page = new EnginePage(
            "<svg style='display: block' width=100 height=100 viewBox='0 0 50 50'>"
            + "<path id=a d='M 1 2 L 3 4 Q 5 6 7 8 Z' fill-rule=evenodd stroke=red stroke-width=3 stroke-dasharray='1 2' stroke-dashoffset=4 />"
            + "<circle id=b cx=10 cy=10 r=5 /></svg>");
        var layout = await page.Layout();
        var shapes = layout.DrawingOrder.Where(static item => item.Kind is DrawingItemKind.Shape).ToArray();
        Assert.Equal(DrawnParts.Fill | DrawnParts.Stroke, shapes[0].Parts);
        var path = shapes[0].Shape!;
        Assert.True(path.Path.IsEvenOdd);
        Assert.Equal(
            [PathSegmentKind.Move, PathSegmentKind.Line, PathSegmentKind.Curve, PathSegmentKind.Close],
            path.Path.Segments.Select(static segment => segment.Kind));
        Assert.Equal(new PointF(7, 8), path.Path.Segments[2].End);
        Assert.Equal(3, path.StrokeWidth);
        Assert.Equal([1f, 2f], path.DashLengths);
        Assert.Equal(4, path.DashOffset);
        Assert.Equal(DrawnParts.Fill, shapes[1].Parts);

        // The coordinates are those of the shape, and the image is twice as large.
        Assert.Equal("5,5 10x10", EnginePage.Describe(shapes[1].Bounds));
        Assert.Equal("10,10 20x20", page.DescribeBounds(layout, "b"));
        Assert.Equal("10,10", DescribePoint(Vector3.Transform(new Vector3(5, 5, 0), Assert.NotNull(shapes[1].Shape!.Transform))));
    }

    // The application needs the content of such elements for each use.
    [Fact]
    public async Task ReferencedElementsHaveContent()
    {
        using var page = new EnginePage(
            "<svg><defs><pattern id=a width=5 height=5><rect id=b width=3 height=4 /></pattern><mask id=c><circle id=d r=3 /></mask>"
            + "<clipPath id=e><text id=f>x</text></clipPath><pattern id=g width=5 height=5><rect fill='url(#g)' width=3 height=4 /></pattern></defs>"
            + "<rect id=h width=20 height=20 fill='url(#a)' mask='url(#c)' clip-path='url(#e)' /></svg>");
        var layout = await page.Layout();
        Assert.Equal("Shape h", EnginePage.DescribeOrder(layout));
        Assert.Equal(["b"], layout.FindContent(page.GetElement("a")).Where(static item => item.Shape is not null).Select(static item => item.Shape!.Element!.Id));
        Assert.Equal(["d"], layout.FindContent(page.GetElement("c")).Where(static item => item.Shape is not null).Select(static item => item.Shape!.Element!.Id));
        Assert.Equal(["x"], layout.FindContent(page.GetElement("e")).Where(static item => item.Text is not null).Select(static item => item.Text!.Text));
        var shape = layout.DrawingOrder.Single(static item => item.Shape is not null);
        Assert.Equal("url(\"#a\")", page.Engine.GetValue(shape, "fill"));
    }

    [Fact]
    public async Task SpecialBordersHavePaths()
    {
        using var page = new EnginePage(
            "<div id=a style='width: 20px; height: 20px; border: 2px solid; border-radius: 5px; corner-shape: bevel'></div>"
            + "<div id=b style='width: 20px; height: 20px; border: 2px solid; border-shape: circle(5px)'></div>");
        var layout = await page.Layout();
        var corners = page.FindBox(layout, "a").BorderOutline!;
        Assert.Equal(0, corners.LineWidth);
        Assert.Equal(PlacementSides.None, corners.ColorSide);
        Assert.Same(corners.Outer, corners.Background);
        Assert.NotSame(corners.Outer, corners.Inner);
        var circle = page.FindBox(layout, "b").BorderOutline!;
        Assert.Equal(2, circle.LineWidth);
        Assert.Equal(PlacementSides.Top, circle.ColorSide);
        Assert.Same(circle.Inner, circle.Background);
    }

    // A foreign object contains usual text, although its element belongs to the image.
    [Fact]
    public async Task OnlyTextOfImageHasFill()
    {
        using var page = new EnginePage(
            "<svg><text y=10>a<tspan>b</tspan></text><foreignObject id=c y=20 width=50 height=20 style='backdrop-filter: invert(1)'>c</foreignObject></svg>");
        var layout = await page.Layout();
        Assert.True(FindText(layout, "a").IsSvgText);
        Assert.True(FindText(layout, "b").IsSvgText);
        Assert.False(FindText(layout, "c").IsSvgText);
        var group = layout.DrawingOrder.Single(static item => item is { Kind: DrawingItemKind.GroupStart, Group.HasEffects: true }).Group!;
        Assert.Same(page.GetElement("c"), group.Element);
        Assert.Equal("0,20 50x20", EnginePage.Describe(group.ReferenceBounds));
    }

    // The insets of the first rule are larger than its place.
    [Theory]
    [InlineData("30px", 0)]
    [InlineData("1px", 1)]
    public async Task RulesHaveLength(string inset, int expectedCount)
    {
        using var page = new EnginePage(
            $"<div style='display: grid; grid-template-columns: 20px 20px; gap: 10px; column-rule: 2px solid; column-rule-inset: {inset}'><p>x</p><p>x</p></div>");
        Assert.Equal(expectedCount, (await page.Layout()).DrawingOrder.Count(static item => item.Kind is DrawingItemKind.Rule));
    }

    [Fact]
    public async Task TitleInterruptsBorder()
    {
        using var page = new EnginePage("<fieldset id=a style='margin: 0; padding: 0; border: 2px solid'><legend style='margin-left: 5px; padding: 0'>xx</legend></fieldset>");
        var box = page.FindBox(await page.Layout(100), "a");
        Assert.Equal("0,0 100x12", EnginePage.Describe(box.Bounds));

        // The border goes through the middle of the title.
        Assert.Equal("0,4 100x8", EnginePage.Describe(box.BorderBounds));
        var gap = Assert.NotNull(box.BorderGap);
        Assert.Equal([7f, 27f], [gap.Left, gap.Right]);
    }
}

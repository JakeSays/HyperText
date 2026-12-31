using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Layout.Geometry;
using HyperText.Layout.Pagination;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Environment;
using HyperText.Style.Pagination;
using HyperText.Style.Selectors;
using Xunit;

namespace HyperText.Painting.Tests.ScrollMarks;

// Which scroll marks are the current ones, and which scroll buttons have an effect
public sealed class ScrollMarkPageTests
{
    private const int Width = 400;
    private const int Height = 300;
    private const string WindowStart = "at ";
    private const string BoxStart = "scroll ";

    // The rules of all documents in the test data. The property "order" shows the states of marks
    // and links, and "opacity" those of buttons.
    private const string SharedRules = """
        body { margin: 0 }
        .m::scroll-marker { content: ""; display: inline-block; width: 10px; height: 10px; order: 5 }
        .n::scroll-marker { content: ""; display: block; width: 30px; height: 20px; margin: 3px; order: 5 }
        .m::scroll-marker:target-current, .n::scroll-marker:target-current { order: 1 }
        .m::scroll-marker:target-before, .n::scroll-marker:target-before { order: 2 }
        .m::scroll-marker:target-after, .n::scroll-marker:target-after { order: 3 }
        .g::scroll-marker-group { height: 25px; background: silver }
        .f::scroll-marker-group { display: flex; width: 60px; height: 15px; overflow: auto; background: silver }
        .i::scroll-marker-group { display: inline-flex; width: 60px; height: 15px }
        .h::scroll-marker-group { position: absolute; width: 50px; top: 5px }
        .b::scroll-button(*) { content: ""; width: 20px; height: 10px }
        .c::scroll-button(right), .c::scroll-button(down) { content: ""; display: block; width: 20px; height: 10px }
        .d::scroll-button(inline-start) { content: ""; float: left; width: 20px; height: 10px }
        .d::scroll-button(block-end) { content: ""; margin: 5px; width: 20px; height: 10px }
        .b::scroll-button(*):disabled, .c::scroll-button(*):disabled, .d::scroll-button(*):disabled { opacity: 0.5 }
        a { display: block; width: 20px; height: 5px; order: 5 }
        a:target-current { order: 1 }
        a:target-before { order: 2 }
        a:target-after { order: 3 }
        """;

    // The order of the buttons in the test data
    private static readonly CssLogicalSide[] Sides = [CssLogicalSide.Top, CssLogicalSide.Right, CssLogicalSide.Bottom, CssLogicalSide.Left];

    // Each line contains a document, and for several scroll positions the states of all marks,
    // buttons and links in Chrome 159.
    [Fact]
    public void StatesAreThoseOfChrome()
    {
        const int DisplayedCount = 5;
        var differences = new List<string>();
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "TestData", "ScrollMarks.txt")))
        {
            var fields = line.Split('\t');
            var actual = Describe(fields[0], fields[1].Split("; "));
            if (actual != fields[1])
            {
                differences.Add($"{fields[0]}\n    Chrome {fields[1]}\n    actual {actual}");
            }
        }

        Assert.True(differences.Count == 0, string.Join('\n', differences.Take(DisplayedCount)));
    }

    // Each column is 100 pixels wide, and there are 10 pixels between two columns.
    [Theory]
    [InlineData(0, "1333")]
    [InlineData(50, "1333")]
    [InlineData(110, "2133")]
    [InlineData(230, "2213")]
    [InlineData(330, "2221")]
    public void ColumnsHaveMarks(int position, string expected)
    {
        var document = Parse(CreateColumns(4));
        using var renderer = CreateRenderer(document);
        Render(renderer);
        Scroll(renderer, document.FindElementById("s")!, position, 0);
        Render(renderer);
        Assert.Equal(expected, FindStates(renderer));
    }

    // The number of marks follows the content.
    [Fact]
    public void ChangedContentHasOtherColumns()
    {
        var document = Parse(CreateColumns(2));
        using var renderer = CreateRenderer(document);
        Render(renderer);
        Assert.Equal("13", FindStates(renderer));
        var element = document.FindElementById("s")!;
        element.InnerHtml += "<p></p><p></p>";
        Render(renderer);
        Assert.Equal("1333", FindStates(renderer));
        element.InnerHtml = "<p></p>";
        Render(renderer);
        Assert.Equal("1", FindStates(renderer));
    }

    private static string CreateColumns(int count)
    {
        const string StyleSheet = "<style>body, p { margin: 0 } p { height: 50px } #s { columns: 1; column-gap: 10px; width: 100px; height: 50px; overflow: hidden; scroll-marker-group: after }"
            + " #s::column::scroll-marker { content: '' }</style>";
        return $"<!DOCTYPE html>{StyleSheet}<div id=s>{string.Concat(Enumerable.Repeat("<p></p>", count))}</div>";
    }

    // Nobody can scroll there, so the page displays the start of the content.
    [Fact]
    public void PaperDisplaysStart()
    {
        const string Markup = "<!DOCTYPE html><style>#s { overflow: auto; height: 100px; scroll-marker-group: after } p { height: 100px } p::scroll-marker { content: '' }"
            + " #s::scroll-button(*) { content: '' } #s::scroll-button(*):disabled { opacity: 0.5 }</style><div id=s><p></p><p></p><p></p></div>";
        var document = Parse(Markup);
        var settings = new PaperSettings(new PageDefaults(Width, Height, 0, 0, 0, 0, false));
        using var renderer = new PageRenderer(document, new StyleEnvironment(DocumentPaginator.CreateMedia(settings), fonts: PageRenderer.CreateMeasurer()));
        renderer.RenderPages(settings, false, out _, TestContext.Current.CancellationToken);
        var style = renderer.Styles.GetStyle(document.FindElementById("s")!);
        Assert.Equal(["0.5", "1", "1", "0.5"], Sides.Select(side => FindOpacity(style, side)));
    }

    // The box of the marks scrolls so that the user can always see the current one.
    [Fact]
    public void GroupScrollsToCurrentMark()
    {
        const string Markup = "<!DOCTYPE html><style>body, p { margin: 0 } #s { overflow: hidden; height: 100px; scroll-marker-group: after } p { height: 100px }"
            + " #s::scroll-marker-group { width: 40px; height: 10px; overflow: hidden; display: flex } p::scroll-marker { content: ''; width: 20px; flex: none }"
            + "</style><div id=s><p></p><p></p><p></p><p></p></div>";
        var document = Parse(Markup);
        using var renderer = CreateRenderer(document);
        Render(renderer);
        Assert.Equal(0, FindGroupPosition());
        Scroll(renderer, document.FindElementById("s")!, 0, 100);
        Render(renderer);
        Assert.Equal(0, FindGroupPosition());
        Scroll(renderer, document.FindElementById("s")!, 0, 300);
        Render(renderer);
        Assert.Equal(40, FindGroupPosition());
        Scroll(renderer, document.FindElementById("s")!, 0, 200);
        Render(renderer);
        Assert.Equal(40, FindGroupPosition());
        Scroll(renderer, document.FindElementById("s")!, 0, 0);
        Render(renderer);
        Assert.Equal(0, FindGroupPosition());

        int FindGroupPosition()
        {
            return renderer.ScrollPositions.Find(renderer.ScrollMarks.Lists[0].Group!).Left.ToInteger();
        }
    }

    private static Document Parse(string markup)
    {
        return new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, TestContext.Current.CancellationToken).Document;
    }

    private static PageRenderer CreateRenderer(Document document)
    {
        var renderer = new PageRenderer(document, new StyleEnvironment(new MediaEnvironment(Width, Height), null, PageRenderer.CreateMeasurer()))
        {
            ScrollbarKind = ScrollbarKind.Hidden,
        };
        renderer.ChangeClock(static () => 0);
        return renderer;
    }

    private static RenderedPage Render(PageRenderer renderer)
    {
        return renderer.Render(CreateSize(), CreateSize(), TestContext.Current.CancellationToken);
    }

    private static PhysicalSize CreateSize()
    {
        return new PhysicalSize(LayoutUnit.FromPixels(Width), LayoutUnit.FromPixels(Height));
    }

    private static void Scroll(PageRenderer renderer, Element element, int left, int top)
    {
        var box = (LayoutBox)Render(renderer).Text.FindBox(element)!;
        renderer.ScrollPositions.Change(box, new PhysicalOffset(LayoutUnit.FromPixels(left), LayoutUnit.FromPixels(top)));
    }

    // A digit for each mark of the first group: 1 for the current one, 2 for those before it, and 3
    // for those after it
    private static string FindStates(PageRenderer renderer)
    {
        return string.Concat(renderer.ScrollMarks.Lists[0].Marks.Select(mark => renderer.Styles.FindPartState(mark.Target) switch
        {
            PartState.Current => '1',
            PartState.BeforeCurrent => '2',
            PartState.AfterCurrent => '3',
            var state => throw new InvalidOperationException($"The state {state} does not fit to a mark."),
        }));
    }

    // The test data contains scroll positions such as "at 0 150" for the window and "scroll e1 0
    // 20" for a box.
    private static string Describe(string markup, string[] expected)
    {
        var document = Parse($"<!DOCTYPE html><style>{SharedRules}</style>{markup}");
        using var renderer = CreateRenderer(document);
        var page = Render(renderer);
        var elements = new List<Element>();
        foreach (var node in document.Descendants)
        {
            if (node is Element element)
            {
                elements.Add(element);
            }
        }

        var descriptions = new List<string>();
        for (var i = 0; i < expected.Length; i++)
        {
            if (!expected[i].StartsWith(WindowStart, StringComparison.Ordinal))
            {
                continue;
            }

            renderer.VisibleArea = new PhysicalRect(ReadOffset(expected[i]), CreateSize());
            descriptions.Add(expected[i]);
            var positions = new Dictionary<string, PhysicalOffset>();
            while (i + 1 < expected.Length && expected[i + 1].StartsWith(BoxStart, StringComparison.Ordinal))
            {
                i++;
                descriptions.Add(expected[i]);
                positions.Add(expected[i].Split(' ')[1], ReadOffset(expected[i]));
            }

            foreach (var element in elements)
            {
                if (page.Text.FindBox(element) is { } node && LayoutFieldset.FindContentBox(node) is { IsScrollContainer: true } box)
                {
                    renderer.ScrollPositions.Change(box, positions.GetValueOrDefault(element.Id ?? ""));
                }
            }

            page = Render(renderer);
            descriptions.AddRange(elements.Select(element => Describe(renderer, element)).Where(static text => text.Length > 0));
        }

        return string.Join("; ", descriptions);
    }

    // The last two words are the position.
    private static PhysicalOffset ReadOffset(string text)
    {
        var words = text.Split(' ');
        return new PhysicalOffset(
            LayoutUnit.FromPixels(float.Parse(words[^2], CultureInfo.InvariantCulture)),
            LayoutUnit.FromPixels(float.Parse(words[^1], CultureInfo.InvariantCulture)));
    }

    private static string Describe(PageRenderer renderer, Element element)
    {
        const string UsualOrder = "5";
        var style = renderer.Styles.GetStyle(element);
        var classes = element.Attributes.Classes;
        var description = "";
        if (element is AnchorElement)
        {
            description += $" link {style.Style.GetResolvedValue(CssPropertyId.Order)}";
        }

        if (classes.Contains("m") || classes.Contains("n"))
        {
            description += $" mark {style.FindPseudoElement(CssPseudoElement.ScrollMarker)?.GetResolvedValue(CssPropertyId.Order).ToString() ?? UsualOrder}";
        }

        if (classes.Contains("b") || classes.Contains("c") || classes.Contains("d"))
        {
            description += $" buttons {string.Join(' ', Sides.Select(side => FindOpacity(style, side)))}";
        }

        return description.Length == 0
            ? ""
            : element.Id + description;
    }

    // The opacity of the button for a direction. Chrome reports the usual value if this button is
    // missing.
    private static string FindOpacity(ElementStyle style, CssLogicalSide side)
    {
        var button = ScrollControl.Buttons.First(button => ScrollControl.FindSide(button, style.Style.Direction) == side);
        return style.FindPseudoElement(button)?.GetResolvedValue(CssPropertyId.Opacity).ToString() ?? "1";
    }
}

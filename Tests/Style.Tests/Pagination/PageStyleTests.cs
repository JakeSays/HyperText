using HyperText.Css;
using HyperText.Style.Environment;
using HyperText.Style.Pagination;
using Xunit;

namespace HyperText.Style.Tests.Pagination;

public sealed class PageStyleTests
{
    private const float PaperWidth = 800;
    private const float PaperHeight = 1000;
    private const float Margin = 40;

    [Fact]
    public void HostChoosesMargins()
    {
        using var document = CreateDocument("p { margin: 1px }");
        var style = CreateStyles(document).GetPageStyle(0, null);

        Assert.Equal("block", GetText(style, CssPropertyId.Display));
        Assert.Equal("40px", GetText(style, CssPropertyId.MarginLeft));
        Assert.Equal("auto", GetText(style, CssPropertyId.Size));
    }

    [Theory]
    [InlineData(false, "7px")]
    [InlineData(true, "40px")]
    public void DocumentChangesMargins(bool hasFixedMargins, string expected)
    {
        using var document = CreateDocument("@page { margin: 7px !important }");
        var style = CreateStyles(document, hasFixedMargins).GetPageStyle(0, null);

        Assert.Equal(expected, GetText(style, CssPropertyId.MarginTop));
    }

    // The rules have the opposite order of their weight.
    [Theory]
    [InlineData(0, "a", "1px")]
    [InlineData(1, "a", "2px")]
    [InlineData(2, "a", "2px")]
    [InlineData(0, null, "3px")]
    [InlineData(1, null, "4px")]
    [InlineData(2, "b", "5px")]
    public void SelectsPages(int index, string? name, string expected)
    {
        using var document = CreateDocument(
            "@page a:first{margin:1px} @page a{margin:2px} @page :first{margin:3px} @page :left{margin:4px} @page{margin:5px}");
        var style = CreateStyles(document).GetPageStyle(index, name);

        Assert.Equal(expected, GetText(style, CssPropertyId.MarginLeft));
    }

    [Theory]
    [InlineData("ltr", 0, "2px")]
    [InlineData("ltr", 1, "1px")]
    [InlineData("rtl", 0, "1px")]
    [InlineData("rtl", 1, "2px")]
    public void DirectionDecidesAboutTheFirstPage(string direction, int index, string expected)
    {
        using var document = CreateDocument($"html {{ direction: {direction} }} @page :left {{ margin: 1px }} @page :right {{ margin: 2px }}");
        var style = CreateStyles(document).GetPageStyle(index, null);

        Assert.Equal(expected, GetText(style, CssPropertyId.MarginLeft));
    }

    [Fact]
    public void LaterLayerWins()
    {
        using var document = CreateDocument("@layer x, y; @layer y { @page { margin: 1px } } @layer x { @page :first { margin: 2px } }");

        Assert.Equal("1px", GetText(CreateStyles(document).GetPageStyle(0, null), CssPropertyId.MarginLeft));
    }

    // A page does not have a position or columns, and its colors come from the root element.
    [Fact]
    public void PageHasFewProperties()
    {
        using var document = CreateDocument("html { color: red } @page { position: absolute; column-count: 3; border: 2px solid; width: 50vw }");
        var style = CreateStyles(document).GetPageStyle(0, null);

        Assert.Equal("static", GetText(style, CssPropertyId.Position));
        Assert.Equal("auto", GetText(style, CssPropertyId.ColumnCount));
        Assert.Equal("rgb(255, 0, 0)", GetText(style, CssPropertyId.BorderLeftColor));
        Assert.Equal("2px", GetText(style, CssPropertyId.BorderLeftWidth));
        Assert.Equal("400px", GetText(style, CssPropertyId.Width));
    }

    [Fact]
    public void ZoomOnlyAffectsLengths()
    {
        using var document = CreateDocument("@page { padding: 3px }");
        var style = CreateStyles(document).GetPageStyle(0, null, 2);

        Assert.Equal(6, style.Edge.PaddingLeft.Number);
        Assert.Equal(2 * Margin, style.Edge.MarginLeft.Number);
    }

    [Fact]
    public void IgnoresDocumentOnRequest()
    {
        using var document = CreateDocument("@page { margin: 7px }");
        var style = CreateStyles(document).GetPageStyle(0, null, 1, true);

        Assert.Equal("40px", GetText(style, CssPropertyId.MarginLeft));
    }

    [Fact]
    public void MarginBoxesInheritFromThePage()
    {
        using var document = CreateDocument("@page { color: red; @top-center { content: 'a' counter(page) } @top-center { margin: 1px } }");
        var styles = CreateStyles(document);
        var pageStyle = styles.GetPageStyle(0, null);
        var style = styles.FindMarginStyle(PageMarginSlot.TopCenter, 0, null, pageStyle)!;

        Assert.Null(styles.FindMarginStyle(PageMarginSlot.TopLeft, 0, null, pageStyle));
        Assert.Equal("\"a\" counter(page)", GetText(style, CssPropertyId.Content));
        Assert.Equal("rgb(255, 0, 0)", GetText(style, CssPropertyId.Color));
        Assert.Equal("1px", GetText(style, CssPropertyId.MarginLeft));
        Assert.Equal("center", GetText(style, CssPropertyId.TextAlign));
        Assert.Equal("middle", GetText(style, CssPropertyId.VerticalAlign));
        Assert.Equal("block", GetText(style, CssPropertyId.Display));
    }

    [Fact]
    public void HostHasLessWeightThanTheDocument()
    {
        using var document = CreateDocument("@page { @bottom-center { content: 'document' } }");
        document.Engine.ChangeUserSheet("@page { @bottom-center { content: 'host' } @bottom-left { content: 'left' } }");
        var styles = CreateStyles(document);
        var pageStyle = styles.GetPageStyle(0, null);

        Assert.Equal("\"document\"", GetText(styles.FindMarginStyle(PageMarginSlot.BottomCenter, 0, null, pageStyle)!, CssPropertyId.Content));
        Assert.Equal("\"left\"", GetText(styles.FindMarginStyle(PageMarginSlot.BottomLeft, 0, null, pageStyle)!, CssPropertyId.Content));
    }

    [Theory]
    [InlineData(false, "auto")]
    [InlineData(true, "avoid")]
    public void TableHeaderStaysTogetherOnPaper(bool isPrint, string expected)
    {
        var environment = new StyleEnvironment(new MediaEnvironment(isPrint: isPrint));
        using var document = new StyledDocument("<table><thead id=t><tr><td>x</thead></table>", null, environment);

        Assert.Equal(expected, document.GetValue("t", "break-inside"));
    }

    private static StyledDocument CreateDocument(string rules)
    {
        var environment = new StyleEnvironment(new MediaEnvironment(isPrint: true));
        return new StyledDocument($"<!DOCTYPE html><style>{rules}</style><p>text", null, environment);
    }

    private static PageStyles CreateStyles(StyledDocument document, bool hasFixedMargins = false)
    {
        return document.Engine.CreatePageStyles(new PageDefaults(PaperWidth, PaperHeight, Margin, Margin, Margin, Margin, hasFixedMargins));
    }

    private static string GetText(ComputedStyle style, CssPropertyId property)
    {
        return style.GetResolvedValue(property).ToString();
    }
}

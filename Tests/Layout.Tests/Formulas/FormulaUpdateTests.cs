using HyperText.Layout.Geometry;
using Xunit;

namespace HyperText.Layout.Tests.Formulas;

// Formulas in a document that changes. Each letter is a square of 10 pixels.
public sealed class FormulaUpdateTests
{
    // Between two other parts, a plus sign has a space of 4/18 of the size of the font at both
    // sides.
    private static readonly LayoutUnit UsualSpace = LayoutUnit.FromPixels(10 * 4 / 18f);

    [Fact]
    public void NeighborsDecideAboutSpaceAroundOperator()
    {
        using var page = new UpdatedPage("<math id=\"a\"><mn id=\"b\">1</mn><mo>+</mo><mn>2</mn></math>");
        var usualWidth = LayoutUnit.FromPixels(30) + UsualSpace + UsualSpace;
        Assert.Equal(usualWidth, GetWidth(page, "a"));

        var number = page.GetElement("b");
        number.Remove();
        page.Update();
        Assert.Equal(LayoutUnit.FromPixels(20), GetWidth(page, "a"));

        var formula = page.GetElement("a");
        formula.InsertBefore(number, formula.FirstChild);
        page.Update();
        Assert.Equal(usualWidth, GetWidth(page, "a"));
    }

    [Fact]
    public void TextsAndAttributesChange()
    {
        using var page = new UpdatedPage("<math id=\"a\"><mrow id=\"b\"><mn id=\"c\">1</mn></mrow><mspace id=\"d\" width=\"10px\"></mspace></math>");
        Assert.Equal(LayoutUnit.FromPixels(20), GetWidth(page, "a"));
        ((Dom.Text)page.GetElement("c").FirstChild!).InsertText(1, "23");
        page.Update();
        Assert.Equal(LayoutUnit.FromPixels(40), GetWidth(page, "a"));

        page.GetElement("d").SetAttribute("width", "50px");
        page.Update();
        Assert.Equal(LayoutUnit.FromPixels(80), GetWidth(page, "a"));

        page.GetElement("b").SetAttribute("mathsize", "20px");
        page.Update();
        Assert.Equal(LayoutUnit.FromPixels(110), GetWidth(page, "a"));
    }

    // Text beside the parts of a formula is not displayed, but it can move into one of them.
    [Fact]
    public void TextMovesIntoPart()
    {
        using var page = new UpdatedPage("<math id=\"a\">ab<mtext id=\"b\"></mtext></math>");
        Assert.Equal(LayoutUnit.Zero, GetWidth(page, "a"));
        page.GetElement("b").AppendChild(page.GetElement("a").FirstChild!);
        page.Update();
        Assert.Equal(LayoutUnit.FromPixels(20), GetWidth(page, "a"));
    }

    private static LayoutUnit GetWidth(UpdatedPage page, string id)
    {
        return page.GetBox(id).LastResult!.Fragment.Size.Width;
    }
}

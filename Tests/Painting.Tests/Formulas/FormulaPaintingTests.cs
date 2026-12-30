using System;
using HyperText.Painting.Tests.Boxes;
using HyperText.Painting.Tests.Fonts;
using Xunit;

namespace HyperText.Painting.Tests.Formulas;

// The fonts of these tests have the table with sizes and large operators for formulas. Their glyphs are rectangles.
public sealed class FormulaPaintingTests
{
    private const string Space = "<mspace style=\"background: red\" width=\"50px\" height=\"20px\"></mspace>";

    [Theory]
    // The lower part is on the baseline, and the line is 70 pixels above it.
    [InlineData("<mfrac>" + Space + Space + "</mfrac>", "rrb----rr-")]
    [InlineData("<mfrac linethickness=\"200%\">" + Space + Space + "</mfrac>", "rrbb----rr")]
    [InlineData("<mfrac linethickness=\"0\">" + Space + Space + "</mfrac>", "rrrr------")]
    public void FractionHasLineFromFont(string markup, string expected)
    {
        using var page = CreatePage(TestFonts.FormulaFraction, markup);
        Assert.Equal(expected, DescribeColumn(page, 2, 10));
    }

    [Fact]
    public void ArrowsGrowWithTheirNeighbors()
    {
        const string High = "<mspace width=\"0\" height=\"100px\"></mspace>";
        using var vertical = CreatePage(TestFonts.FormulaArrows, "<mrow><mo lspace=\"0\" rspace=\"0\">\u295C</mo>" + High + "</mrow>");
        Assert.Equal("bbbbbbbbbb--", DescribeColumn(vertical, 0, 12));

        const string Wide = "<mspace width=\"100px\" height=\"10px\"></mspace>";
        using var horizontal = CreatePage(TestFonts.FormulaArrows, "<mover>" + Wide + "<mo lspace=\"0\" rspace=\"0\">\u295A</mo></mover>");
        Assert.Equal("bbbbbbbbbb--", horizontal.DescribeRow(0, 12));
        Assert.Equal("------------", horizontal.DescribeRow(1, 12));
    }

    [Fact]
    public void LargeOperatorConsistsOfParts()
    {
        const string Operator = "<mo lspace=\"0\" rspace=\"0\">\u2AFF</mo>";
        using var usual = CreatePage(TestFonts.FormulaOperator, Operator);
        Assert.Equal("b-------", usual.DescribeRow(0, 8));
        using var large = CreatePage(TestFonts.FormulaOperator, "<mstyle displaystyle=\"true\">" + Operator + "</mstyle>");
        Assert.Equal("-bbbbbb-", large.DescribeRow(0, 8));
        Assert.Equal("-b------", large.DescribeRow(3, 8));
        Assert.Equal("bb------", large.DescribeRow(6, 8));
    }

    [Theory]
    [InlineData("<msup><mspace></mspace><mspace id=\"a\"></mspace></msup>", 8)]
    [InlineData("<msup><mspace></mspace><msup><mspace></mspace><mspace id=\"a\"></mspace></msup></msup>", 4)]
    [InlineData("<mfrac><mspace id=\"a\"></mspace><mspace></mspace></mfrac>", 8)]
    [InlineData("<mstyle displaystyle=\"true\"><mfrac><mspace id=\"a\"></mspace><mspace></mspace></mfrac></mstyle>", 10)]
    [InlineData("<mstyle scriptlevel=\"2\"><mspace id=\"a\"></mspace></mstyle>", 4)]
    public void ScriptsHaveSizesFromFont(string markup, float expected)
    {
        using var page = CreatePage(TestFonts.FormulaScripts, markup);
        Assert.Equal(expected, page.Page.Tree.Engine.GetStyle(page.GetElement("a")).Style.Font.FontSize, 0.001f);
    }

    // The size of the font is 10 pixels.
    private static DrawnPage CreatePage(string font, string markup)
    {
        var file = Convert.ToBase64String(TestFonts.Load(font));
        return new DrawnPage($$"""
            <style>
                @font-face { font-family: a; src: url(data:font/woff;base64,{{file}}) }
                math { font: 10px a; color: blue; vertical-align: top }
                mfrac { padding: 0 }
            </style><math>{{markup}}</math>
            """);
    }

    // The colors of squares below each other, each as one letter
    private static string DescribeColumn(DrawnPage page, int column, int count)
    {
        var colors = "";
        for (var i = 0; i < count; i++)
        {
            colors += page.DescribeRow(i, column + 1)[column];
        }

        return colors;
    }
}
